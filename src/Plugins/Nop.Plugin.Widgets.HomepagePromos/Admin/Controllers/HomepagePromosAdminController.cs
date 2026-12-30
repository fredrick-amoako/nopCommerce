using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Widgets.HomepagePromos.Admin.Factories;
using Nop.Plugin.Widgets.HomepagePromos.Admin.Models;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Plugin.Widgets.HomepagePromos.Services;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.HomepagePromos.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
[ValidateIpAddress]
[AuthorizeAdmin]
[SaveSelectedTab]
public class HomepagePromosAdminController : BasePluginController
{
    #region Fields

    private const string VIEWS = "~/Plugins/Widgets.HomepagePromos/Admin/Views/";

    private readonly DealOrderingService _dealOrderingService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;
    private readonly IStoreMappingService _storeMappingService;
    private readonly IWorkContext _workContext;
    private readonly PromoAdminModelFactory _modelFactory;
    private readonly PromoInstallationService _installationService;
    private readonly PromoPublishingService _publishingService;
    private readonly PromoService _promoService;

    #endregion

    #region Ctor

    public HomepagePromosAdminController(DealOrderingService dealOrderingService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService,
        IStoreMappingService storeMappingService,
        IWorkContext workContext,
        PromoAdminModelFactory modelFactory,
        PromoInstallationService installationService,
        PromoPublishingService publishingService,
        PromoService promoService)
    {
        _dealOrderingService = dealOrderingService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
        _storeMappingService = storeMappingService;
        _workContext = workContext;
        _modelFactory = modelFactory;
        _installationService = installationService;
        _publishingService = publishingService;
        _promoService = promoService;
    }

    #endregion

    #region Utilities

    private async Task<DateTime?> ToUtcAsync(DateTime? userTime) =>
        userTime.HasValue
            ? _dateTimeHelper.ConvertToUtcTime(userTime.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync())
            : null;

    private async Task<PromoSection> ApplySectionModelAsync(PromoSectionModel model, PromoSection section)
    {
        section = model.ToEntity(section);
        section.StartDateUtc = await ToUtcAsync(model.StartDateUtc);
        section.EndDateUtc = await ToUtcAsync(model.EndDateUtc);
        section.LimitedToStores = model.SelectedStoreIds.Any();
        if (!HomepagePromosDefaults.WidgetZones.Contains(section.WidgetZone))
            section.WidgetZone = HomepagePromosDefaults.WidgetZones[0];
        if (section.SectionType is not (PromoSectionType.CategoryShelf or PromoSectionType.FlashSale))
            section.CategoryId = 0;
        return section;
    }

    /// <summary>
    /// Checks the rules that depend on the section type
    /// </summary>
    private async Task ValidateItemAsync(PromoItemModel model, PromoSection section)
    {
        if (section.SectionType == PromoSectionType.MainBanner)
        {
            //the banner image is the whole point; a link is optional
            if (model.PictureId == 0)
                ModelState.AddModelError(nameof(model.PictureId), await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Item.Fields.PictureId.Required"));
        }
        else if (model.CategoryId == 0 && string.IsNullOrWhiteSpace(model.Url))
            ModelState.AddModelError(nameof(model.Url), await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Item.Fields.Url.Required"));
    }

    private static PromoItem NormalizeItem(PromoItem item, PromoSection section)
    {
        if (section.SectionType != PromoSectionType.MainBanner)
            item.MobilePictureId = 0;
        if (section.SectionType is not (PromoSectionType.HeroCarousel or PromoSectionType.PromoMosaic))
            item.PictureFillsCard = false;
        return NormalizeItem(item);
    }

    private static PromoItem NormalizeItem(PromoItem item)
    {
        if (!HomepagePromosDefaults.Themes.Contains(item.Theme))
            item.Theme = "light";
        item.Url = string.IsNullOrWhiteSpace(item.Url) ? null : item.Url.Trim();
        return item;
    }

    #endregion

    #region Configure

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<HomepagePromosSettings>();
        return View(VIEWS + "Configure.cshtml", _modelFactory.PrepareConfigurationModel(settings));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var settings = await _settingService.LoadSettingAsync<HomepagePromosSettings>();
        settings.HideDefaultSlider = model.HideDefaultSlider;
        settings.ShowDealsFirst = model.ShowDealsFirst;
        await _settingService.SaveSettingAsync(settings);
        if (settings.ShowDealsFirst)
            await _dealOrderingService.ReorderAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return await Configure();
    }

    #endregion

    #region Sections

    public IActionResult Index() => RedirectToAction("List");

    [CheckPermission(HomepagePromosDefaults.Permissions.VIEW)]
    public async Task<IActionResult> List()
    {
        var model = await _modelFactory.PrepareSectionSearchModelAsync(new PromoSectionSearchModel());
        return View(VIEWS + "List.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.VIEW)]
    public async Task<IActionResult> List(PromoSectionSearchModel searchModel) =>
        Json(await _modelFactory.PrepareSectionListModelAsync(searchModel));

    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> Create()
    {
        var model = await _modelFactory.PrepareSectionModelAsync(new PromoSectionModel(), null);
        return View(VIEWS + "Create.cshtml", model);
    }

    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> Create(PromoSectionModel model, bool continueEditing)
    {
        if (ModelState.IsValid)
        {
            var section = await ApplySectionModelAsync(model, new PromoSection());
            await _promoService.InsertSectionAsync(section);
            await _storeMappingService.SaveStoreMappingsAsync(section, model.SelectedStoreIds);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Added"));

            //card-based sections go straight to editing so cards can be added
            return continueEditing || PromoSectionModel.TypeUsesItems(section.SectionType)
                ? RedirectToAction("Edit", new { id = section.Id })
                : RedirectToAction("List");
        }

        model = await _modelFactory.PrepareSectionModelAsync(model, null, true);
        return View(VIEWS + "Create.cshtml", model);
    }

    [CheckPermission(HomepagePromosDefaults.Permissions.VIEW)]
    public async Task<IActionResult> Edit(int id)
    {
        var section = await _promoService.GetSectionByIdAsync(id);
        if (section == null)
            return RedirectToAction("List");

        var model = await _modelFactory.PrepareSectionModelAsync(null, section);
        return View(VIEWS + "Edit.cshtml", model);
    }

    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> Edit(PromoSectionModel model, bool continueEditing)
    {
        var section = await _promoService.GetSectionByIdAsync(model.Id);
        if (section == null)
            return RedirectToAction("List");

        if (ModelState.IsValid)
        {
            section = await ApplySectionModelAsync(model, section);
            await _promoService.UpdateSectionAsync(section);
            await _storeMappingService.SaveStoreMappingsAsync(section, model.SelectedStoreIds);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Updated"));

            return continueEditing ? RedirectToAction("Edit", new { id = section.Id }) : RedirectToAction("List");
        }

        model = await _modelFactory.PrepareSectionModelAsync(model, section, true);
        return View(VIEWS + "Edit.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _promoService.GetSectionByIdAsync(id) is PromoSection section)
        {
            await _promoService.DeleteSectionAsync(section);
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Section.Deleted"));
        }

        return RedirectToAction("List");
    }

    #endregion

    #region Items

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.VIEW)]
    public async Task<IActionResult> Items(PromoItemSearchModel searchModel)
    {
        var section = await _promoService.GetSectionByIdAsync(searchModel.SectionId)
            ?? throw new ArgumentException("No section found with the specified id");

        return Json(await _modelFactory.PrepareItemListModelAsync(searchModel, section));
    }

    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> ItemCreatePopup(int sectionId)
    {
        var section = await _promoService.GetSectionByIdAsync(sectionId);
        if (section == null)
            return RedirectToAction("List");

        var model = await _modelFactory.PrepareItemModelAsync(new PromoItemModel(), null, section);
        return View(VIEWS + "ItemCreatePopup.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> ItemCreatePopup(PromoItemModel model)
    {
        var section = await _promoService.GetSectionByIdAsync(model.SectionId);
        if (section == null)
            return RedirectToAction("List");

        await ValidateItemAsync(model, section);
        if (ModelState.IsValid)
        {
            var item = NormalizeItem(model.ToEntity<PromoItem>(), section);
            item.SectionId = section.Id;
            await _promoService.InsertItemAsync(item);

            ViewBag.RefreshPage = true;
        }

        model = await _modelFactory.PrepareItemModelAsync(model, null, section);
        return View(VIEWS + "ItemCreatePopup.cshtml", model);
    }

    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> ItemEditPopup(int id)
    {
        var item = await _promoService.GetItemByIdAsync(id);
        var section = item == null ? null : await _promoService.GetSectionByIdAsync(item.SectionId);
        if (section == null)
            return RedirectToAction("List");

        var model = await _modelFactory.PrepareItemModelAsync(null, item, section);
        return View(VIEWS + "ItemEditPopup.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> ItemEditPopup(PromoItemModel model)
    {
        var item = await _promoService.GetItemByIdAsync(model.Id);
        var section = item == null ? null : await _promoService.GetSectionByIdAsync(item.SectionId);
        if (section == null)
            return RedirectToAction("List");

        await ValidateItemAsync(model, section);
        if (ModelState.IsValid)
        {
            item = NormalizeItem(model.ToEntity(item), section);
            item.SectionId = section.Id;
            await _promoService.UpdateItemAsync(item);

            ViewBag.RefreshPage = true;
        }

        model = await _modelFactory.PrepareItemModelAsync(model, item, section);
        return View(VIEWS + "ItemEditPopup.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> ItemDelete(int id)
    {
        var item = await _promoService.GetItemByIdAsync(id)
            ?? throw new ArgumentException("No card found with the specified id", nameof(id));

        await _promoService.DeleteItemAsync(item);
        return new NullJsonResult();
    }

    #endregion

    #region Samples

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.MANAGE)]
    public async Task<IActionResult> AddSamples()
    {
        //only offered while there are no sections, so it never mixes with real promotions
        if (await _installationService.InstallSampleLayoutAsync())
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Samples.Added"));

        return RedirectToAction("List");
    }

    #endregion

    #region Publishing

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.PUBLISH)]
    public async Task<IActionResult> Publish(PromoSectionSearchModel model)
    {
        if (!await _publishingService.HasUnpublishedChangesAsync())
        {
            _notificationService.WarningNotification(await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Publish.NothingToPublish"));
            return RedirectToAction("List");
        }

        var publication = await _publishingService.PublishDraftAsync(await _workContext.GetCurrentCustomerAsync(), model.PublishNote);
        _notificationService.SuccessNotification(string.Format(
            await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.Publish.Done"), publication.Version));

        return RedirectToAction("List");
    }

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.VIEW)]
    public async Task<IActionResult> Publications(PromoPublicationSearchModel searchModel) =>
        Json(await _modelFactory.PreparePublicationListModelAsync(searchModel));

    [HttpPost]
    [CheckPermission(HomepagePromosDefaults.Permissions.PUBLISH)]
    public async Task<IActionResult> Republish(int id)
    {
        var publication = await _promoService.GetPublicationByIdAsync(id);
        if (publication == null)
            return RedirectToAction("List");

        var republished = await _publishingService.RepublishAsync(publication, await _workContext.GetCurrentCustomerAsync());
        _notificationService.SuccessNotification(string.Format(
            await _localizationService.GetResourceAsync("Plugins.Widgets.HomepagePromos.History.Republished"),
            publication.Version, republished.Version));

        return RedirectToAction("List");
    }

    #endregion
}
