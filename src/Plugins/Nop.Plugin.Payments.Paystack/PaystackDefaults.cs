namespace Nop.Plugin.Payments.Paystack;

/// <summary>
/// Paystack API and route defaults
/// </summary>
public static class PaystackDefaults
{
    /// <summary>
    /// Paystack API base address
    /// </summary>
    public const string BASE_ADDRESS = "https://api.paystack.co";

    /// <summary>
    /// Initialize transaction endpoint
    /// </summary>
    public const string INITIALIZE_TRANSACTION_ENDPOINT = "/transaction/initialize";

    /// <summary>
    /// Verify transaction endpoint (append /{reference})
    /// </summary>
    public const string VERIFY_TRANSACTION_ENDPOINT = "/transaction/verify";

    /// <summary>
    /// Route name for customer callback (redirect after payment)
    /// </summary>
    public const string CALLBACK_ROUTE_NAME = "Plugin.Payments.Paystack.Callback";

    /// <summary>
    /// Route name for webhook (server-to-server)
    /// </summary>
    public const string WEBHOOK_ROUTE_NAME = "Plugin.Payments.Paystack.Webhook";

    /// <summary>
    /// Route name for popup complete (redirect opener and close popup)
    /// </summary>
    public const string COMPLETE_ROUTE_NAME = "Plugin.Payments.Paystack.Complete";

    /// <summary>
    /// Call back url for payment processing
    /// </summary>
    public const string PAYSTACK_CALLBACK_ENDPOINT = "paystack/callback";

    /// <summary>
    /// Plugin system name (matches plugin.json)
    /// </summary>
    public const string SYSTEM_NAME = "Payments.Paystack";

    /// <summary>
    /// The only webhook event that confirms a payment
    /// </summary>
    public const string CHARGE_SUCCESS_EVENT = "charge.success";

    public const string CANCEL_PAYMENT = "Plugin.Payments.Paystack.CancelPayment";
    
    public const string POPUP_URL = "paystack/show-popup";

    /// <summary>
    /// Name, type and period (seconds) of the task that cancels unpaid orders
    /// </summary>
    public static (string Name, string Type, int Period) CancelUnpaidOrdersTask =>
        ("Cancel unpaid orders (Paystack plugin)", "Nop.Plugin.Payments.Paystack.Services.CancelUnpaidOrdersTask", 300);
}
