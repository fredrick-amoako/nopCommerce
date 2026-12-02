using System.Linq.Expressions;
using FluentValidation;
using Nop.Plugin.Widgets.ThemeColors.Services;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Widgets.ThemeColors.Models;

public class ConfigurationModelValidator : BaseNopValidator<ConfigurationModel>
{
    public ConfigurationModelValidator(ILocalizationService localizationService)
    {
        void Color(Expression<Func<ConfigurationModel, string>> property) =>
            RuleFor(property)
                .Must(value => string.IsNullOrWhiteSpace(value) || ThemePalette.IsValidHex(ThemePalette.Normalize(value)))
                .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.ThemeColors.Fields.Color.Invalid"));

        Color(x => x.PrimaryColor);
        Color(x => x.PrimaryDarkColor);
        Color(x => x.HeadingColor);
        Color(x => x.AccentColor);
        Color(x => x.PriceColor);
        Color(x => x.SaleColor);
        Color(x => x.TextColor);
        Color(x => x.SoftBackgroundColor);
    }
}
