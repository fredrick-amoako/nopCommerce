namespace Nop.Plugin.Payments.Paystack.Services;

/// <summary>
/// Serialises the steps that change a Paystack order's payment state (marking it paid, cancelling it unpaid).
/// The callback, the webhook, the popup's cancel link and the unpaid-order task can all act on the same order
/// at the same moment; holding this lock while re-reading and updating the order means a payment that lands
/// mid-cancel is never overwritten, and an order is never cancelled after it has been marked paid.
/// </summary>
public static class PaystackOrderLock
{
    public static SemaphoreSlim Instance { get; } = new(1, 1);
}
