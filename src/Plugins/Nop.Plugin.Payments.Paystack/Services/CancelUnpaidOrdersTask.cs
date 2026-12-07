using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Payments.Paystack.Services;

/// <summary>
/// Cancels Paystack orders left unpaid longer than <see cref="PaystackPaymentSettings.PendingOrderTimeoutMinutes"/>,
/// so stock held by an abandoned checkout (e.g. the only unit of a flash deal) goes back on sale.
/// Each order is checked with Paystack first; anything paid is marked paid instead of cancelled.
/// </summary>
public class CancelUnpaidOrdersTask : IScheduleTask
{
    /// <summary>
    /// How long to keep retrying an order whose payment Paystack can't confirm either way, or reports as still in progress
    /// </summary>
    private const int VERIFICATION_RETRY_HOURS = 2;

    private readonly ILogger _logger;
    private readonly IOrderService _orderService;
    private readonly IPaystackTransactionService _transactionService;
    private readonly ISettingService _settingService;
    private readonly PaystackOrderCanceller _orderCanceller;
    private readonly PaystackPaymentVerifier _paymentVerifier;

    public CancelUnpaidOrdersTask(ILogger logger,
        IOrderService orderService,
        IPaystackTransactionService transactionService,
        ISettingService settingService,
        PaystackOrderCanceller orderCanceller,
        PaystackPaymentVerifier paymentVerifier)
    {
        _logger = logger;
        _orderService = orderService;
        _transactionService = transactionService;
        _settingService = settingService;
        _orderCanceller = orderCanceller;
        _paymentVerifier = paymentVerifier;
    }

    public async Task ExecuteAsync()
    {
        var settings = await _settingService.LoadSettingAsync<PaystackPaymentSettings>();
        if (settings.PendingOrderTimeoutMinutes <= 0)
            return;

        var cutoff = DateTime.UtcNow.AddMinutes(-settings.PendingOrderTimeoutMinutes);
        var orders = await _orderService.SearchOrdersAsync(
            paymentMethodSystemName: PaystackDefaults.SYSTEM_NAME,
            createdToUtc: cutoff,
            osIds: [(int)OrderStatus.Pending],
            psIds: [(int)PaymentStatus.Pending],
            pageSize: 100);

        foreach (var order in orders)
        {
            try
            {
                var transaction = await _transactionService.GetTransactionByOrderIdAsync(order.Id);
                if (transaction != null)
                {
                    var result = await _paymentVerifier.VerifyAndMarkPaidAsync(transaction.Reference, "timeout check");
                    if (result.IsPaid)
                        continue;

                    //Paystack couldn't be reached: don't risk cancelling a paid order, try again next run.
                    //After a couple of hours give up waiting (a reference Paystack never heard of fails the same way);
                    //a payment that still turns up later gets flagged on the order by the verifier.
                    //The same goes for a payment Paystack says is still in progress (e.g. a mobile money
                    //prompt waiting for approval): cancelling now would take the money for a cancelled order
                    if ((result.Reason == PaystackPaymentVerifier.VERIFICATION_FAILED || result.IsInProgress)
                        && order.CreatedOnUtc > DateTime.UtcNow.AddHours(-VERIFICATION_RETRY_HOURS))
                        continue;
                }

                var cancelled = await _orderCanceller.CancelUnpaidOrderAsync(order,
                    $"Order cancelled automatically: not paid within {settings.PendingOrderTimeoutMinutes} minutes.",
                    displayNoteToCustomer: true);

                if (cancelled)
                    await _logger.InformationAsync($"[Paystack] Order {order.CustomOrderNumber} cancelled: unpaid after {settings.PendingOrderTimeoutMinutes} minutes.");
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"[Paystack] Couldn't process unpaid order {order.CustomOrderNumber}: {ex.Message}", ex);
            }
        }
    }
}
