using FluentValidation;
using Nop.Plugin.Widgets.HomepagePromos.Admin.Models;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Widgets.HomepagePromos.Admin.Validators;

public class PromoSectionValidator : BaseNopValidator<PromoSectionModel>
{
    public PromoSectionValidator(ILocalizationService localizationService)
    {
        RuleFor(x => x.Name).NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Fields.Name.Required"));

        RuleFor(x => x.CategoryId).GreaterThan(0)
            .When(x => x.SectionTypeId == (int)PromoSectionType.CategoryShelf)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId.Required"));

        RuleFor(x => x.EndDateUtc).GreaterThan(x => x.StartDateUtc)
            .When(x => x.StartDateUtc.HasValue && x.EndDateUtc.HasValue)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Fields.EndDate.AfterStart"));

        RuleFor(x => x.MaxProducts).InclusiveBetween(1, 50);

        SetDatabaseValidationRules<PromoSection>();
    }
}

public class PromoItemValidator : BaseNopValidator<PromoItemModel>
{
    public PromoItemValidator(ILocalizationService localizationService)
    {
        RuleFor(x => x.Title).NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Item.Fields.Title.Required"));

        RuleFor(x => x.Url).NotEmpty()
            .When(x => x.CategoryId == 0)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Item.Fields.Url.Required"));

        SetDatabaseValidationRules<PromoItem>();
    }
}
