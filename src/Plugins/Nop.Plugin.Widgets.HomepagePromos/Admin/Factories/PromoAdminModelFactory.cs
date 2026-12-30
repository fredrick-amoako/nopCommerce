using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Plugin.Widgets.HomepagePromos.Admin.Models;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Factories;
using Nop.Web.Framework.Models.Extensions;

namespace Nop.Plugin.Widgets.HomepagePromos.Admin.Factories;

/// <summary>
/// Prepares the admin models
/// </summary>
public class PromoAdminModelFactory
{
    #region Fields

    private readonly IBaseAdminModelFactory _baseAdminModelFactory;
    private readonly ICategoryService _categoryService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;
    private readonly IPictureService _pictureService;
    private readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
    private readonly IWebHelper _webHelper;
    private readonly PromoPublishingService _publishingService;
    private readonly PromoService _promoService;

    #endregion

    #region Ctor

    public PromoAdminModelFactory(IBaseAdminModelFactory baseAdminModelFactory,
        ICategoryService categoryService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
        IWebHelper webHelper,
        PromoPublishingService publishingService,
        PromoService promoService)
    {
        _baseAdminModelFactory = baseAdminModelFactory;
        _categoryService = categoryService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _pictureService = pictureService;
        _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
        _webHelper = webHelper;
        _publishingService = publishingService;
        _promoService = promoService;
    }

    #endregion

    #region Utilities

    private async Task<string> SectionTypeNameAsync(PromoSectionType type) =>
        await _localizationService.GetResourceAsync($"Plugins.Widgets.HomepagePromos.SectionType.{type}");

    private async Task<string> ZoneNameAsync(string zone) =>
        await _localizationService.GetResourceAsync($"Plugins.Widgets.HomepagePromos.Zone.{zone}");

    private async Task<string> CustomerNameAsync(int customerId)
    {
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return "-";
        var fullName = await _customerService.GetCustomerFullNameAsync(customer);
        return string.IsNullOrWhiteSpace(fullName) ? customer.Email ?? "-" : fullName;
    }

    private async Task<DateTime?> ToUserTimeAsync(DateTime? utc) =>
        utc.HasValue ? await _dateTimeHelper.ConvertToUserTimeAsync(utc.Value, DateTimeKind.Utc) : null;

    private async Task PrepareCategoriesAsync(IList<SelectListItem> items)
    {
        if (items.Any())
            return;
        await _baseAdminModelFactory.PrepareCategoriesAsync(items, true, "-");
        items[0].Value = "0";
    }

    #endregion

    #region Configuration

    public ConfigurationModel PrepareConfigurationModel(HomepagePromosSettings settings) =>
        new() { HideDefaultSlider = settings.HideDefaultSlider, ShowDealsFirst = settings.ShowDealsFirst };

    #endregion

    #region Sections

    public async Task<PromoSectionSearchModel> PrepareSectionSearchModelAsync(PromoSectionSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var latest = await _promoService.GetLatestPublicationAsync();
        searchModel.HasPublication = latest != null;
        if (latest != null)
        {
            searchModel.LiveVersion = latest.Version;
            searchModel.LivePublishedOn = await _dateTimeHelper.ConvertToUserTimeAsync(latest.PublishedOnUtc, DateTimeKind.Utc);
            searchModel.LivePublishedBy = await CustomerNameAsync(latest.PublishedByCustomerId);
        }

        searchModel.HasUnpublishedChanges = await _publishingService.HasUnpublishedChangesAsync();
        searchModel.HasSections = (await _promoService.GetSectionsAsync(pageSize: 1)).TotalCount > 0;
        searchModel.CanManage = await _permissionService.AuthorizeAsync(HomepagePromosDefaults.Permissions.MANAGE);
        searchModel.CanPublish = await _permissionService.AuthorizeAsync(HomepagePromosDefaults.Permissions.PUBLISH);
        searchModel.PreviewUrl = $"{_webHelper.GetStoreLocation()}?{HomepagePromosDefaults.PreviewQueryParameter}=draft";

        searchModel.SetGridPageSize(100);
        searchModel.PublicationSearchModel.SetGridPageSize(10);

        return searchModel;
    }

    public async Task<PromoSectionListModel> PrepareSectionListModelAsync(PromoSectionSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var sections = await _promoService.GetSectionsAsync(pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

        return await new PromoSectionListModel().PrepareToGridAsync(searchModel, sections, () =>
            sections.SelectAwait(async section =>
            {
                var model = section.ToModel<PromoSectionModel>();
                model.SectionTypeName = await SectionTypeNameAsync(section.SectionType);
                model.WidgetZoneName = await ZoneNameAsync(section.WidgetZone);
                model.UsesItems = PromoSectionModel.TypeUsesItems(section.SectionType);
                model.ItemCount = model.UsesItems ? (await _promoService.GetItemsBySectionIdAsync(section.Id)).Count : 0;

                var start = await ToUserTimeAsync(section.StartDateUtc);
                var end = await ToUserTimeAsync(section.EndDateUtc);
                model.Schedule = (start, end) switch
                {
                    (null, null) => "Always",
                    (not null, null) => $"From {start:g}",
                    (null, not null) => $"Until {end:g}",
                    _ => $"{start:g} – {end:g}"
                };

                return model;
            }));
    }

    public async Task<PromoSectionModel> PrepareSectionModelAsync(PromoSectionModel model, PromoSection section, bool excludeProperties = false)
    {
        if (section != null)
        {
            model ??= section.ToModel<PromoSectionModel>();
            if (!excludeProperties)
            {
                model.StartDateUtc = await ToUserTimeAsync(section.StartDateUtc);
                model.EndDateUtc = await ToUserTimeAsync(section.EndDateUtc);
            }

            model.PromoItemSearchModel.SectionId = section.Id;
            model.PromoItemSearchModel.SetGridPageSize(50);
        }

        if (section == null && !excludeProperties)
        {
            model.Published = true;
            model.MaxProducts = 12;
            model.SectionTypeId = (int)PromoSectionType.HeroCarousel;
            model.WidgetZone = HomepagePromosDefaults.WidgetZones[0];
        }

        model.UsesItems = PromoSectionModel.TypeUsesItems((PromoSectionType)model.SectionTypeId);

        foreach (var type in Enum.GetValues<PromoSectionType>())
            model.AvailableSectionTypes.Add(new SelectListItem(await SectionTypeNameAsync(type), ((int)type).ToString()));

        foreach (var zone in HomepagePromosDefaults.WidgetZones)
            model.AvailableWidgetZones.Add(new SelectListItem(await ZoneNameAsync(zone), zone));

        await PrepareCategoriesAsync(model.AvailableCategories);
        await _storeMappingSupportedModelFactory.PrepareModelStoresAsync(model, section, excludeProperties);

        return model;
    }

    #endregion

    #region Items

    public async Task<PromoItemListModel> PrepareItemListModelAsync(PromoItemSearchModel searchModel, PromoSection section)
    {
        ArgumentNullException.ThrowIfNull(searchModel);
        ArgumentNullException.ThrowIfNull(section);

        var items = (await _promoService.GetItemsBySectionIdAsync(section.Id)).ToPagedList(searchModel);

        return await new PromoItemListModel().PrepareToGridAsync(searchModel, items, () =>
            items.SelectAwait(async item =>
            {
                var model = item.ToModel<PromoItemModel>();
                model.SectionType = section.SectionType;

                var pictureId = item.PictureId;
                if (pictureId == 0 && await _categoryService.GetCategoryByIdAsync(item.CategoryId) is { } category)
                    pictureId = category.PictureId;
                model.PictureThumbnailUrl = await _pictureService.GetPictureUrlAsync(pictureId, 75);

                model.LinkSummary = !string.IsNullOrEmpty(item.Url)
                    ? item.Url
                    : (await _categoryService.GetCategoryByIdAsync(item.CategoryId))?.Name ?? "-";

                return model;
            }));
    }

    public async Task<PromoItemModel> PrepareItemModelAsync(PromoItemModel model, PromoItem item, PromoSection section)
    {
        ArgumentNullException.ThrowIfNull(section);

        if (item != null)
            model ??= item.ToModel<PromoItemModel>();

        if (item == null && model.Theme == null)
        {
            var count = (await _promoService.GetItemsBySectionIdAsync(section.Id)).Count;
            model.DisplayOrder = (count + 1) * 10;
            model.Theme = section.SectionType switch
            {
                PromoSectionType.AdBanner => "navy",
                PromoSectionType.EventBanner => "bright",
                _ => "blue"
            };
            if (section.SectionType == PromoSectionType.AdBanner)
                model.Label = "Sponsored";
        }

        model.SectionId = section.Id;
        model.SectionType = section.SectionType;

        await PrepareCategoriesAsync(model.AvailableCategories);
        foreach (var theme in HomepagePromosDefaults.Themes)
            model.AvailableThemes.Add(new SelectListItem(
                await _localizationService.GetResourceAsync($"Plugins.Widgets.HomepagePromos.Theme.{theme}"), theme));

        return model;
    }

    #endregion

    #region Publications

    public async Task<PromoPublicationListModel> PreparePublicationListModelAsync(PromoPublicationSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var publications = await _promoService.GetPublicationsAsync(searchModel.Page - 1, searchModel.PageSize);
        var liveId = (await _promoService.GetLatestPublicationAsync())?.Id;

        return await new PromoPublicationListModel().PrepareToGridAsync(searchModel, publications, () =>
            publications.SelectAwait(async publication => new PromoPublicationModel
            {
                Id = publication.Id,
                Version = publication.Version,
                PublishedOn = await _dateTimeHelper.ConvertToUserTimeAsync(publication.PublishedOnUtc, DateTimeKind.Utc),
                PublishedBy = await CustomerNameAsync(publication.PublishedByCustomerId),
                Note = publication.Note,
                SectionCount = PromoPublishingService.CountSections(publication),
                IsLive = publication.Id == liveId
            }));
    }

    #endregion
}
