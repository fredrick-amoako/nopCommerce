using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Discounts;
using Nop.Services.Orders;

namespace Nop.Plugin.Payments.Paystack.Services;

/// <summary>
/// Cancels an unpaid Paystack order: returns the reserved stock, voids the payment and frees any
/// discount it used (so a once-per-customer deal can be claimed again after an abandoned checkout).
/// Used when the customer closes the Paystack popup and by the pending-order timeout task.
/// </summary>
public class PaystackOrderCanceller
{
    private readonly IDiscountService _discountService;
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;

    public PaystackOrderCanceller(IDiscountService discountService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService)
    {
        _discountService = discountService;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
    }

    /// <summary>
    /// Cancel the order if it is still unpaid. Callers must check with Paystack first that it wasn't paid.
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="note">Order note to add</param>
    /// <param name="displayNoteToCustomer">Whether the customer sees the note on their order page</param>
    /// <returns>True if the order is now cancelled</returns>
    public async Task<bool> CancelUnpaidOrderAsync(Order order, string note, bool displayNoteToCustomer)
    {
        await PaystackOrderLock.Instance.WaitAsync();
        try
        {
            //re-read inside the lock: a callback or webhook may have just marked it paid, and cancelling the
            //caller's stale copy would write the old "pending" payment status back over the payment
            order = await _orderService.GetOrderByIdAsync(order.Id);
            if (order == null || order.OrderStatus != OrderStatus.Pending || order.PaymentStatus != PaymentStatus.Pending)
                return false;

            //cancel through the order processing service so reserved stock is returned
            if (!_orderProcessingService.CanCancelOrder(order))
                return false;
            await _orderProcessingService.CancelOrderAsync(order, false);

            order = await _orderService.GetOrderByIdAsync(order.Id);
            if (order.OrderStatus != OrderStatus.Cancelled)
                return false;

            if (order.PaymentStatus == PaymentStatus.Pending)
            {
                order.PaymentStatus = PaymentStatus.Voided;
                await _orderService.UpdateOrderAsync(order);
            }

            //nopCommerce keeps discount usage for cancelled orders, which would count against
            //"N times per customer" limits; an unpaid order shouldn't use up the customer's deal
            var usages = await _discountService.GetAllDiscountUsageHistoryAsync(orderId: order.Id);
            foreach (var usage in usages)
                await _discountService.DeleteDiscountUsageHistoryAsync(usage);

            await _orderService.InsertOrderNoteAsync(new OrderNote
            {
                OrderId = order.Id,
                Note = note,
                DisplayToCustomer = displayNoteToCustomer,
                CreatedOnUtc = DateTime.UtcNow
            });

            return true;
        }
        finally
        {
            PaystackOrderLock.Instance.Release();
        }
    }
}
