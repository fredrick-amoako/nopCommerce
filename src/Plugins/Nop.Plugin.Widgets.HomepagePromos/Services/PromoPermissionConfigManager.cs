using Nop.Core.Domain.Customers;
using Nop.Services.Security;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Homepage promotions permission configuration manager
/// </summary>
public class PromoPermissionConfigManager : IPermissionConfigManager
{
    /// <summary>
    /// Gets all permission configurations
    /// </summary>
    public IList<PermissionConfig> AllConfigs => new List<PermissionConfig>
    {
        new("Admin area. Homepage promotions. View", HomepagePromosDefaults.Permissions.VIEW, nameof(StandardPermission.ContentManagement), NopCustomerDefaults.AdministratorsRoleName),
        new("Admin area. Homepage promotions. Create, edit, delete", HomepagePromosDefaults.Permissions.MANAGE, nameof(StandardPermission.ContentManagement), NopCustomerDefaults.AdministratorsRoleName),
        new("Admin area. Homepage promotions. Publish", HomepagePromosDefaults.Permissions.PUBLISH, nameof(StandardPermission.ContentManagement), NopCustomerDefaults.AdministratorsRoleName)
    };
}
