using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.Paystack.Models;
using Nop.Plugin.Payments.Paystack.Services;
using Nop.Services.Orders;
using Nop.Web.Framework.Controllers;

namespace Nop.Plugin.Payments.Paystack.Controllers;

/// <summary>
/// Paystack popup controller for handling popup-based payments
/// </summary>
[AutoValidateAntiforgeryToken]
public class PaystackController : BasePluginController
{
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly IPaystackTransactionService _transactionService;
    private readonly IWorkContext _workContext;
    private readonly PaystackPaymentVerifier _paymentVerifier;

    public PaystackController(
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IPaystackTransactionService transactionService,
        IWorkContext workContext,
        PaystackPaymentVerifier paymentVerifier)
    {
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _transactionService = transactionService;
        _workContext = workContext;
        _paymentVerifier = paymentVerifier;
    }

    /// <summary>
    /// Show popup page with Paystack JavaScript
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ShowPopupAsync(string accessCode, string reference, int orderId)
    {
        if (string.IsNullOrWhiteSpace(accessCode) || string.IsNullOrWhiteSpace(reference) || orderId <= 0)
            return RedirectToRoute("Homepage");

        var transaction = await _transactionService.GetTransactionAsync(reference);
        if (transaction == null || transaction.OrderId != orderId)
            return RedirectToRoute("Homepage");

        var order = await GetCustomerPaystackOrderAsync(orderId);
        if (order == null)
            return RedirectToRoute("Homepage");

        if (order.PaymentStatus == PaymentStatus.Paid)
            return RedirectToRoute("CheckoutCompleted", new { orderId });

        var model = new ShowPopupModel
        {
            AccessCode = accessCode,
            Reference = reference,
            OrderId = orderId,
            CallbackUrl = Url.Action("Callback", "PaystackCallback", null, Request.Scheme)
        };

        return View("~/Plugins/Payments.Paystack/Views/ShowPopup.cshtml", model);
    }

    /// <summary>
    /// Cancel payment and cancel the order (customer closed the Paystack popup)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CancelPaymentAsync(int orderId)
    {
        if (orderId <= 0)
            return RedirectToRoute("Homepage");

        //only the customer who placed the order can cancel it
        var order = await GetCustomerPaystackOrderAsync(orderId);
        if (order == null)
            return RedirectToRoute("Homepage");

        if (order.OrderStatus != OrderStatus.Pending || order.PaymentStatus != PaymentStatus.Pending)
            return RedirectToRoute("OrderDetails", new { orderId });

        //the popup can report "closed" even though the charge went through (e.g. closed right after paying),
        //so ask Paystack before cancelling a paid order
        var transaction = await _transactionService.GetTransactionByOrderIdAsync(order.Id);
        if (transaction != null)
        {
            var result = await _paymentVerifier.VerifyAndMarkPaidAsync(transaction.Reference, "cancel check");
            if (result.IsPaid)
                return RedirectToRoute("CheckoutCompleted", new { orderId });
        }

        //cancel through the order processing service so reserved stock is returned
        if (_orderProcessingService.CanCancelOrder(order))
            await _orderProcessingService.CancelOrderAsync(order, false);

        order = await _orderService.GetOrderByIdAsync(order.Id);
        if (order.OrderStatus == OrderStatus.Cancelled && order.PaymentStatus == PaymentStatus.Pending)
        {
            order.PaymentStatus = PaymentStatus.Voided;
            await _orderService.UpdateOrderAsync(order);
        }

        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = "Payment cancelled by customer at the Paystack popup",
            DisplayToCustomer = true,
            CreatedOnUtc = DateTime.UtcNow
        });

        return RedirectToRoute("OrderDetails", new { orderId });
    }

    /// <summary>
    /// Get a Paystack order only if it belongs to the current customer (guest or registered)
    /// </summary>
    private async Task<Order?> GetCustomerPaystackOrderAsync(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted)
            return null;

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (order.CustomerId != customer.Id)
            return null;

        if (!string.Equals(order.PaymentMethodSystemName, PaystackDefaults.SYSTEM_NAME, StringComparison.OrdinalIgnoreCase))
            return null;

        return order;
    }
}
