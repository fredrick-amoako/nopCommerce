using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Logging;
using Nop.Services.Orders;

namespace Nop.Plugin.Payments.Paystack.Services;

/// <summary>
/// The single place where a Paystack payment is confirmed and an order marked as paid.
/// Used by the customer callback, the webhook and the cancel page, so every path applies the same checks:
/// the transaction is re-verified with Paystack's API (never trusting the browser or the webhook body),
/// and the reference, status, amount and currency must all match the order before it is marked paid.
/// </summary>
public class PaystackPaymentVerifier
{
    //callback and webhook can arrive at the same moment for the same payment (and the unpaid-order task can be
    //cancelling it); serialise the "mark as paid" step so the order is only processed (and emails sent) once
    private static SemaphoreSlim _markPaidLock => PaystackOrderLock.Instance;

    /// <summary>
    /// Reason returned when Paystack couldn't be reached (or doesn't know the reference); the payment state is unknown
    /// </summary>
    public const string VERIFICATION_FAILED = "Verification failed";

    private readonly ILogger _logger;
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly IPaystackTransactionService _transactionService;
    private readonly PaystackPaymentClient _paymentClient;

    public PaystackPaymentVerifier(ILogger logger,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IPaystackTransactionService transactionService,
        PaystackPaymentClient paymentClient)
    {
        _logger = logger;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _transactionService = transactionService;
        _paymentClient = paymentClient;
    }

    /// <summary>
    /// Verify a transaction with Paystack and, if it is a successful payment of the right amount, mark its order as paid
    /// </summary>
    /// <param name="reference">Paystack transaction reference</param>
    /// <param name="source">Where the request came from (for notes and logs), e.g. "callback" or "webhook"</param>
    public async Task<PaystackVerificationResult> VerifyAndMarkPaidAsync(string reference, string source)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return PaystackVerificationResult.Failed(null, "No reference");

        var transaction = await _transactionService.GetTransactionAsync(reference);
        if (transaction == null)
            return PaystackVerificationResult.Failed(null, "Unknown reference");

        var order = await _orderService.GetOrderByIdAsync(transaction.OrderId);
        if (order == null || order.Deleted)
            return PaystackVerificationResult.Failed(null, "Order not found");

        if (!string.Equals(order.PaymentMethodSystemName, PaystackDefaults.SYSTEM_NAME, StringComparison.OrdinalIgnoreCase))
            return PaystackVerificationResult.Failed(order, "Order was not placed with Paystack");

        if (order.PaymentStatus == PaymentStatus.Paid)
            return PaystackVerificationResult.Paid(order);

        var verify = await _paymentClient.VerifyTransactionAsync(reference);
        if (verify?.Status != true || verify.Data == null)
        {
            //couldn't reach Paystack or it doesn't know the reference: leave the order pending, a later webhook/callback can retry
            await _transactionService.UpdateTransactionStatusAsync(reference, "verify_failed", verify?.Message);
            return PaystackVerificationResult.Failed(order, VERIFICATION_FAILED);
        }

        var data = verify.Data;

        if (!string.Equals(data.Reference, reference, StringComparison.Ordinal))
            return await RejectAsync(order, reference, source, $"reference mismatch (Paystack returned '{data.Reference}')");

        if (!string.Equals(data.Status, "success", StringComparison.OrdinalIgnoreCase))
        {
            await _transactionService.UpdateTransactionStatusAsync(reference, data.Status, data.GatewayResponse);
            return PaystackVerificationResult.Failed(order, $"Payment status is '{data.Status}'") with { GatewayStatus = data.Status };
        }

        //Paystack amounts are in the currency's subunit (pesewas for GHS)
        var expectedAmount = PaystackPaymentClient.ToSubunit(order.OrderTotal);
        if (data.Amount != expectedAmount)
            return await RejectAsync(order, reference, source, $"amount mismatch (paid {data.Amount / 100m:0.00}, order total {expectedAmount / 100m:0.00})");

        if (!string.IsNullOrEmpty(transaction.Currency) &&
            !string.Equals(data.Currency, transaction.Currency, StringComparison.OrdinalIgnoreCase))
            return await RejectAsync(order, reference, source, $"currency mismatch (paid in {data.Currency}, expected {transaction.Currency})");

        await _markPaidLock.WaitAsync();
        try
        {
            //re-read inside the lock: the other path may have just marked it paid
            order = await _orderService.GetOrderByIdAsync(order.Id);
            if (order.PaymentStatus == PaymentStatus.Paid)
                return PaystackVerificationResult.Paid(order);

            await _transactionService.UpdateTransactionStatusAsync(reference, data.Status, data.GatewayResponse);

            if (!_orderProcessingService.CanMarkOrderAsPaid(order))
            {
                //money arrived for an order that was already cancelled (e.g. paid after the unpaid-order timeout):
                //the stock may have been sold to someone else, so staff must refund or re-instate it by hand
                await AddOrderNoteAsync(order, $"Paystack payment RECEIVED ({source}) but the order is {order.OrderStatus}: " +
                    $"reference {reference}, {data.Currency} {data.Amount / 100m:0.00}. Refund the customer in the Paystack dashboard or re-instate the order.");
                await _logger.WarningAsync($"[Paystack] Order {order.CustomOrderNumber}: payment {reference} received but the order is {order.OrderStatus}. Refund or re-instate it.");

                return PaystackVerificationResult.Failed(order, $"Order can't be marked as paid (status {order.OrderStatus})");
            }

            order.CaptureTransactionId = reference;
            order.CaptureTransactionResult = $"Paystack {data.Channel} payment verified via {source}";
            await _orderService.UpdateOrderAsync(order);

            await _orderProcessingService.MarkOrderAsPaidAsync(order);

            await AddOrderNoteAsync(order, $"Paystack payment verified via {source}: reference {reference}, " +
                $"{data.Currency} {data.Amount / 100m:0.00}, channel {data.Channel}.");

            return PaystackVerificationResult.Paid(order);
        }
        finally
        {
            _markPaidLock.Release();
        }
    }

    private async Task<PaystackVerificationResult> RejectAsync(Order order, string reference, string source, string reason)
    {
        await _transactionService.UpdateTransactionStatusAsync(reference, "rejected", reason);
        await AddOrderNoteAsync(order, $"Paystack payment NOT accepted ({source}): {reason}. Reference {reference}. Check this payment in the Paystack dashboard.");
        await _logger.WarningAsync($"[Paystack] Order {order.CustomOrderNumber}: payment rejected via {source}: {reason}. Reference {reference}.");

        return PaystackVerificationResult.Failed(order, reason);
    }

    private async Task AddOrderNoteAsync(Order order, string note)
    {
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = note,
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}

/// <summary>
/// Outcome of verifying a Paystack payment
/// </summary>
public record PaystackVerificationResult(bool IsPaid, Order? Order, string? Reason)
{
    /// <summary>
    /// Paystack's own status for the transaction when it isn't "success" (e.g. "abandoned", "ongoing", "failed")
    /// </summary>
    public string? GatewayStatus { get; init; }

    /// <summary>
    /// Whether Paystack says the customer is still part-way through paying (e.g. approving a mobile money prompt)
    /// </summary>
    public bool IsInProgress => GatewayStatus?.ToLowerInvariant() is "ongoing" or "pending" or "processing" or "queued";

    public static PaystackVerificationResult Paid(Order order) => new(true, order, null);

    public static PaystackVerificationResult Failed(Order? order, string reason) => new(false, order, reason);
}
