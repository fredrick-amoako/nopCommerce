using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Nop.Plugin.Payments.Paystack.Models;
using Nop.Plugin.Payments.Paystack.Services;
using Nop.Services.Logging;

namespace Nop.Plugin.Payments.Paystack.Controllers;

/// <summary>
/// Paystack callback controller for popup payment flow
/// </summary>
[AllowAnonymous]
[AutoValidateAntiforgeryToken]
public class PaystackCallbackController : Controller
{
    private readonly ILogger _logger;
    private readonly IPaystackTransactionService _transactionService;
    private readonly PaystackPaymentSettings _settings;
    private readonly PaystackPaymentVerifier _paymentVerifier;

    public PaystackCallbackController(
        ILogger logger,
        IPaystackTransactionService transactionService,
        PaystackPaymentSettings settings,
        PaystackPaymentVerifier paymentVerifier)
    {
        _logger = logger;
        _transactionService = transactionService;
        _settings = settings;
        _paymentVerifier = paymentVerifier;
    }

    /// <summary>
    /// Customer redirect after popup payment completion.
    /// The reference comes from the browser, so it is only used to look the payment up; the verifier
    /// confirms status, amount and currency with Paystack's API before anything is marked paid.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> CallbackAsync(string reference, string? trxref = null)
    {
        var refToUse = !string.IsNullOrWhiteSpace(reference) ? reference : trxref;
        if (string.IsNullOrWhiteSpace(refToUse))
            return RedirectToRoute("Homepage");

        var result = await _paymentVerifier.VerifyAndMarkPaidAsync(refToUse, "callback");
        if (result.Order == null)
            return RedirectToRoute("Homepage");

        Response.Cookies.Delete("PaystackPopup");

        return result.IsPaid
            ? RedirectToRoute("CheckoutCompleted", new { orderId = result.Order.Id })
            : RedirectToRoute("OrderDetails", new { orderId = result.Order.Id });
    }

    /// <summary>
    /// Webhook for payment status updates (server-to-server from Paystack).
    /// Paystack can't send an antiforgery token, so the request is authenticated by its HMAC signature instead.
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook()
    {
        string payload;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            payload = await reader.ReadToEndAsync();

        //check the signature before acting on anything in the body
        var signature = Request.Headers["X-Paystack-Signature"].FirstOrDefault() ?? string.Empty;
        if (_settings.EnableWebhookValidation && !IsValidSignature(payload, signature))
        {
            await _logger.WarningAsync("[Paystack] Webhook rejected: invalid or missing signature.");
            return StatusCode(401);
        }

        PaystackWebhookEvent? webhookEvent;
        try
        {
            webhookEvent = JsonConvert.DeserializeObject<PaystackWebhookEvent>(payload);
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        //only a successful charge confirms a payment; acknowledge everything else so Paystack doesn't retry
        if (webhookEvent?.Data == null ||
            !string.Equals(webhookEvent.Event, PaystackDefaults.CHARGE_SUCCESS_EVENT, StringComparison.OrdinalIgnoreCase))
            return Ok();

        //don't trust the status/amount in the body: re-verify with Paystack and check against the order
        await _paymentVerifier.VerifyAndMarkPaidAsync(webhookEvent.Data.Reference, "webhook");

        return Ok();
    }

    /// <summary>
    /// Popup complete page - closes popup and redirects parent
    /// </summary>
    [HttpGet]
    public IActionResult Complete(int orderId, string? status = null)
    {
        var redirectUrl = string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase)
            ? Url.RouteUrl("OrderDetails", new { orderId })
            : Url.RouteUrl("CheckoutCompleted", new { orderId });

        return View("~/Plugins/Payments.Paystack/Views/Complete.cshtml", redirectUrl ?? "");
    }

    /// <summary>
    /// Paystack signs webhooks with the account's secret key (HMAC SHA512). A separate webhook secret, if one
    /// was configured, is also accepted so existing setups keep working.
    /// </summary>
    private bool IsValidSignature(string payload, string signature)
    {
        if (_transactionService.ValidateWebhookSignature(payload, signature, _settings.SecretKey))
            return true;

        return !string.IsNullOrWhiteSpace(_settings.WebhookSecret) &&
            _transactionService.ValidateWebhookSignature(payload, signature, _settings.WebhookSecret);
    }
}
