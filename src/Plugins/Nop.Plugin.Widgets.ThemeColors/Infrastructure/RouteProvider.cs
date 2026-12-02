using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.ThemeColors.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(name: ThemeColorsDefaults.ConfigurationRouteName,
            pattern: "Admin/ThemeColors/Configure",
            defaults: new { controller = "ThemeColors", action = "Configure", area = AreaNames.ADMIN });
    }

    public int Priority => 0;
}
