using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.Paystack.Components;
using Nop.Plugin.Payments.Paystack.Models;
using Nop.Plugin.Payments.Paystack.Services;
using Nop.Plugin.Payments.Paystack.Validators;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Logging;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Payments.Paystack;

/// <summary>
/// Paystack payment method plugin
/// </summary>
public class PaystackPaymentMethod : BasePlugin, IPaymentMethod
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localizationService;
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly PaystackPaymentClient _paymentClient;
    private readonly IPaystackTransactionService _transactionService;
    private readonly IStoreContext _storeContext;
    private readonly IAddressService _addressService;
    private readonly ICustomerService _customerService;
    private readonly IWorkContext _workContext;
    private readonly ICurrencyService _currencyService;
    private readonly CurrencySettings _currencySettings;
    private readonly ILogger _logger;
    private readonly IScheduleTaskService _scheduleTaskService;

    public PaystackPaymentMethod(
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IOrderTotalCalculationService orderTotalCalculationService,
        ISettingService settingService,
        IWebHelper webHelper,
        PaystackPaymentClient paymentClient,
        IPaystackTransactionService transactionService,
        IStoreContext storeContext,
        IAddressService addressService,
        ICustomerService customerService,
        IWorkContext workContext,
        ICurrencyService currencyService,
        CurrencySettings currencySettings,
        ILogger logger,
        IScheduleTaskService scheduleTaskService)
    {
        _currencyService = currencyService;
        _currencySettings = currencySettings;
        _logger = logger;
        _scheduleTaskService = scheduleTaskService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _paymentClient = paymentClient;
        _transactionService = transactionService;
        _storeContext = storeContext;
        _addressService = addressService;
        _customerService = customerService;
        _workContext = workContext;
    }

    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        //the order is always created as Pending. It becomes Paid only after PaystackPaymentVerifier has confirmed
        //the transaction with Paystack's API (callback or webhook). Nothing sent by the browser can mark it paid.
        return Task.FromResult(new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Pending });
    }

    public async Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
    {
        var order = postProcessPaymentRequest.Order;
        if (order == null)
            return;

        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        var email = customer?.Email ?? billingAddress?.Email;
        if (string.IsNullOrWhiteSpace(email))
            return;

        //order totals are stored in the primary store currency, so charge in that currency
        var orderTotal = order.OrderTotal;
        var currencyCode = (await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId))?.CurrencyCode;
        var callbackUrl = $"{_webHelper.GetStoreLocation()}{PaystackDefaults.PAYSTACK_CALLBACK_ENDPOINT}";
        var metadata = new { order_id = order.Id, order_number = order.CustomOrderNumber };
        var initializeTransactionResponse = await _paymentClient.InitializeTransactionAsync(email, orderTotal, currencyCode, null, callbackUrl, metadata);

        if (initializeTransactionResponse?.Status != true || initializeTransactionResponse.Data == null || string.IsNullOrWhiteSpace(initializeTransactionResponse.Data.AccessCode))
        {
            await _logger.WarningAsync($"[Paystack] Could not start payment for order {order.CustomOrderNumber}: {initializeTransactionResponse?.Message}");
            return;
        }

        var reference = initializeTransactionResponse.Data.Reference;

        await _transactionService.InsertTransactionAsync(
            reference,
            email,
            orderTotal,
            currencyCode ?? string.Empty,
            order.Id
        );

        // Redirect to popup page - this interrupts the normal checkout flow
        var popupUrl = $"{_webHelper.GetStoreLocation()}{PaystackDefaults.POPUP_URL}?accessCode={initializeTransactionResponse.Data.AccessCode}&reference={reference}&orderId={order.Id}";
        _httpContextAccessor.HttpContext?.Response.Redirect(popupUrl);
    }

    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(false);
    }

    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
        => Task.FromResult(new CapturePaymentResult { Errors = new[] { "Capture not supported" } });

    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
        => Task.FromResult(new RefundPaymentResult { Errors = new[] { "Refund not supported" } });

    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
        => Task.FromResult(new VoidPaymentResult { Errors = new[] { "Void not supported" } });

    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
        => Task.FromResult(new CancelRecurringPaymentResult());

    public Task<bool> CanRePostProcessPaymentAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return Task.FromResult(false);
    }

    public async Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        var email = await ResolveEmailFromFormOrCustomerAsync(form);
        var validator = new PaymentInfoValidator(_localizationService);
        var model = new PaymentInfoModel { Email = email };
        var result = await validator.ValidateAsync(model);
        return result.IsValid ? [] : result.Errors.Select(e => e.ErrorMessage).ToList();
    }

    public async Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        var resolvedEmail = await ResolveEmailFromFormOrCustomerAsync(form);

        return new ProcessPaymentRequest
        {
            CustomValues =
            [
                new CustomValue("Email", resolvedEmail)
            ]
        };
    }

    private async Task<string> ResolveEmailFromFormOrCustomerAsync(IFormCollection form)
    {
        var email = form["Email"].ToString();
        if (!string.IsNullOrEmpty(email))
            return email;
        var billingEmail = form["BillingNewAddress.Email"].ToString();
        if (!string.IsNullOrEmpty(billingEmail))
            return billingEmail;
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null)
            return "";
        email = customer.Email ?? "";
        if (!string.IsNullOrEmpty(email))
            return email;
        var billingAddress = await _customerService.GetCustomerBillingAddressAsync(customer);
        return billingAddress?.Email ?? "";
    }

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/PaystackConfiguration/Configure";

    public Type GetPublicViewComponent() => typeof(PaymentPaystackViewComponent);

    public override async Task InstallAsync()
    {
        var settings = new PaystackPaymentSettings
        {
            SecretKey = "",
            PublicKey = "",
            WebhookSecret = "",
            AdditionalFee = 0,
            AdditionalFeePercentage = false,
            PendingOrderTimeoutMinutes = 15
        };
        await _settingService.SaveSettingAsync(settings);

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Payments.Paystack.Instructions"] = "Configure your Paystack API keys and callback URL. Use your Secret Key and Public Key from the Paystack Dashboard.",
            ["Plugins.Payments.Paystack.PaymentMethodDescription"] = "You will be redirected to Paystack to complete the payment.",
            ["Plugins.Payments.Paystack.Fields.SecretKey"] = "Secret Key",
            ["Plugins.Payments.Paystack.Fields.SecretKey.Hint"] = "Your Paystack Secret Key (starts with sk_test_ or sk_live_). Do NOT use the Public Key (pk_).",
            ["Plugins.Payments.Paystack.Fields.PublicKey"] = "Public Key",
            ["Plugins.Payments.Paystack.Fields.CallbackUrl"] = "Callback URL",
            ["Plugins.Payments.Paystack.Fields.CallbackUrl.Hint"] = "URL where the customer is redirected after payment (e.g. {0}/paystack/callback)",
            ["Plugins.Payments.Paystack.Fields.WebhookSecret"] = "Webhook Secret",
            ["Plugins.Payments.Paystack.Fields.WebhookSecret.Hint"] = "Optional. Leave empty to use Secret Key for webhook signature verification.",
            ["Plugins.Payments.Paystack.Fields.AdditionalFee"] = "Additional Fee",
            ["Plugins.Payments.Paystack.Fields.AdditionalFeePercentage"] = "Additional Fee (percentage)",
            ["Plugins.Payments.Paystack.Fields.Email"] = "Email",
            ["Plugins.Payments.Paystack.Fields.Email.Required"] = "Email is required.",
            ["Plugins.Payments.Paystack.PaymentNote"] = "You will be redirected to Paystack to complete the payment securely."
        });

        await AddCancelUnpaidOrdersTaskAsync();

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        //1.01: unpaid orders are cancelled after a timeout (stores installed before this get the task and default here)
        await AddCancelUnpaidOrdersTaskAsync();

        var settings = await _settingService.LoadSettingAsync<PaystackPaymentSettings>();
        if (!await _settingService.SettingExistsAsync(settings, s => s.PendingOrderTimeoutMinutes))
            await _settingService.SetSettingAsync<int>("paystackpaymentsettings.pendingordertimeoutminutes", 15);

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    private async Task AddCancelUnpaidOrdersTaskAsync()
    {
        if (await _scheduleTaskService.GetTaskByTypeAsync(PaystackDefaults.CancelUnpaidOrdersTask.Type) is not null)
            return;

        await _scheduleTaskService.InsertTaskAsync(new()
        {
            Enabled = true,
            StopOnError = false,
            LastEnabledUtc = DateTime.UtcNow,
            Name = PaystackDefaults.CancelUnpaidOrdersTask.Name,
            Type = PaystackDefaults.CancelUnpaidOrdersTask.Type,
            Seconds = PaystackDefaults.CancelUnpaidOrdersTask.Period
        });
    }

    public override async Task UninstallAsync()
    {
        var task = await _scheduleTaskService.GetTaskByTypeAsync(PaystackDefaults.CancelUnpaidOrdersTask.Type);
        if (task is not null)
            await _scheduleTaskService.DeleteTaskAsync(task);

        await _settingService.DeleteSettingAsync<PaystackPaymentSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.Paystack");
        await base.UninstallAsync();
    }

    public async Task<string> GetPaymentMethodDescriptionAsync()
        => await _localizationService.GetResourceAsync("Plugins.Payments.Paystack.PaymentMethodDescription");

    public async Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var settings = await _settingService.LoadSettingAsync<PaystackPaymentSettings>(store.Id);
        if (settings.AdditionalFee <= 0)
            return 0;

        if (!settings.AdditionalFeePercentage)
            return settings.AdditionalFee;

        //the total must exclude the payment fee: the total with it asks this method for the fee again,
        //which recursed until the process crashed with a stack overflow
        var (orderTotal, _, _, _, _, _) = await _orderTotalCalculationService
            .GetShoppingCartTotalAsync(cart, usePaymentMethodAdditionalFee: false);
        return orderTotal.HasValue ? (orderTotal.Value * settings.AdditionalFee / 100m) : 0;
    }

    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        => Task.FromResult(new ProcessPaymentResult { Errors = [ "Recurring payments not supported" ] });

    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.Manual;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;
    public bool SkipPaymentInfo => false;
}
