using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Widgets.HomepagePromos.Services;

namespace Nop.Plugin.Widgets.HomepagePromos.Infrastructure;

/// <summary>
/// Registers plugin services on application startup
/// </summary>
public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<PromoService>();
        services.AddScoped<PromoPublishingService>();
        services.AddScoped<PromoInstallationService>();
        services.AddScoped<Admin.Factories.PromoAdminModelFactory>();
        services.AddScoped<Public.Factories.PromoModelFactory>();
        services.AddScoped<FlashDealService>();
        services.AddScoped<DealOrderingService>();
        services.AddScoped<Public.Factories.FlashDealModelFactory>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3000;
}
