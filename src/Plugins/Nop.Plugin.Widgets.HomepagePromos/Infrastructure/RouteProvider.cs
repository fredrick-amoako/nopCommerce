using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.HomepagePromos.Infrastructure;

/// <summary>
/// Represents plugin route provider
/// </summary>
public class RouteProvider : IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(name: HomepagePromosDefaults.Routes.ConfigurationRouteName,
            pattern: "Admin/HomepagePromosAdmin/Configure",
            defaults: new { controller = "HomepagePromosAdmin", action = "Configure", area = AreaNames.ADMIN });
    }

    public int Priority => 0;
}
