using Nop.Core;
using Nop.Core.Domain.Security;
using Nop.Data;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Installs locales and settings, and adds the optional sample promotions
/// </summary>
public class PromoInstallationService
{
    #region Fields

    private readonly ICategoryService _categoryService;
    private readonly ILocalizationService _localizationService;
    private readonly IRepository<PermissionRecord> _permissionRepository;
    private readonly ISettingService _settingService;
    private readonly PromoService _promoService;

    #endregion

    #region Ctor

    public PromoInstallationService(ICategoryService categoryService,
        ILocalizationService localizationService,
        IRepository<PermissionRecord> permissionRepository,
        ISettingService settingService,
        PromoService promoService)
    {
        _categoryService = categoryService;
        _localizationService = localizationService;
        _permissionRepository = permissionRepository;
        _settingService = settingService;
        _promoService = promoService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Adds sample promotions to the draft (staff choose this on the empty promotions page).
    /// Nothing reaches customers until the draft is published.
    /// Cards are linked to categories by name and skipped when the category doesn't exist.
    /// </summary>
    /// <returns>False when sections already exist and nothing was added</returns>
    public async Task<bool> InstallSampleLayoutAsync()
    {
        if ((await _promoService.GetSectionsAsync(pageSize: 1)).TotalCount > 0)
            return false;

        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        int Cat(string name) => categories.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Id ?? 0;

        async Task AddAsync(PromoSection section, params PromoItem[] items)
        {
            section.Published = true;
            section.MaxProducts = section.MaxProducts == 0 ? 12 : section.MaxProducts;
            await _promoService.InsertSectionAsync(section);
            var order = 0;
            foreach (var item in items.Where(i => i.CategoryId > 0 || !string.IsNullOrEmpty(i.Url)))
            {
                item.SectionId = section.Id;
                item.DisplayOrder = order += 10;
                await _promoService.InsertItemAsync(item);
            }
        }

        var top = PublicWidgetZones.HomepageTop;
        var middle = PublicWidgetZones.HomepageBeforeProducts;

        await AddAsync(new PromoSection { Name = "Hero carousel", SectionType = PromoSectionType.HeroCarousel, WidgetZone = top, DisplayOrder = 10 },
            new PromoItem { Eyebrow = "Laptops & desktops", Title = "Work-from-anywhere tech, priced right", CtaText = "Shop computers", CategoryId = Cat("Notebooks"), Theme = "blue", BadgePrefix = "Save up to", BadgeValue = "30", BadgeSuffix = "%" },
            new PromoItem { Eyebrow = "New season", Title = "Fresh fits for every day", CtaText = "Shop apparel", CategoryId = Cat("Clothing"), Theme = "yellow", BadgePrefix = "From", BadgeValue = "$9" },
            new PromoItem { Eyebrow = "Stay connected", Title = "Phones that keep up with you", CtaText = "Shop phones", CategoryId = Cat("Cell phones"), Theme = "navy", BadgePrefix = "Up to", BadgeValue = "25", BadgeSuffix = "% off" },
            new PromoItem { Eyebrow = "Little luxuries", Title = "Jewelry they'll treasure", CtaText = "Shop jewelry", CategoryId = Cat("Jewelry"), Theme = "blush" });

        await AddAsync(new PromoSection { Name = "Weekend sale banner", SectionType = PromoSectionType.EventBanner, WidgetZone = top, DisplayOrder = 20 },
            new PromoItem { Label = "Weekend Sale", Eyebrow = "Ends Sunday at midnight", Title = "Big savings across the store", CtaText = "Shop the sale", Url = "/newproducts", Theme = "bright" },
            new PromoItem { Eyebrow = "Coming up next", Title = "Gift guide drops Monday", CategoryId = Cat("Gift Cards"), Theme = "yellow" });

        await AddAsync(new PromoSection { Name = "Today's deals", SectionType = PromoSectionType.DealShelf, WidgetZone = middle, DisplayOrder = 10, Title = "Today's deals", Subtitle = "Limited-time prices on popular picks.", ViewAllUrl = "/newproducts" });

        await AddAsync(new PromoSection { Name = "Shop by need tiles", SectionType = PromoSectionType.PromoMosaic, WidgetZone = middle, DisplayOrder = 20, Title = "Shop by what you need" },
            new PromoItem { Title = "Upgrade your setup", Text = "Desktops built for work and play", CtaText = "Shop desktops", CategoryId = Cat("Desktops"), Theme = "sky", IsLarge = true },
            new PromoItem { Title = "Snap it", CtaText = "Cameras", CategoryId = Cat("Camera & photo"), Theme = "mint" },
            new PromoItem { Title = "Step out", CtaText = "Shoes", CategoryId = Cat("Shoes"), Theme = "light" },
            new PromoItem { Title = "Good reads", CtaText = "Books", CategoryId = Cat("Books"), Theme = "blush" },
            new PromoItem { Title = "Give the easy gift", CtaText = "Gift cards", CategoryId = Cat("Gift Cards"), Theme = "yellow" });

        await AddAsync(new PromoSection { Name = "Notebooks shelf", SectionType = PromoSectionType.CategoryShelf, WidgetZone = middle, DisplayOrder = 30, Title = "Top picks in notebooks", Subtitle = "Powerful laptops for every budget.", CategoryId = Cat("Notebooks"), MaxProducts = 10 });

        await AddAsync(new PromoSection { Name = "Software ad", SectionType = PromoSectionType.AdBanner, WidgetZone = middle, DisplayOrder = 35 },
            new PromoItem { Label = "Sponsored", Eyebrow = "Software", Title = "Get more done with productivity apps", Text = "Download instantly, install in minutes.", CtaText = "Browse software", CategoryId = Cat("Software"), Theme = "navy" });

        await AddAsync(new PromoSection { Name = "Clothing shelf", SectionType = PromoSectionType.CategoryShelf, WidgetZone = middle, DisplayOrder = 40, Title = "Wardrobe refresh", Subtitle = "Everyday clothing you'll reach for.", CategoryId = Cat("Clothing"), MaxProducts = 10 });

        await AddAsync(new PromoSection { Name = "Accessories ad", SectionType = PromoSectionType.AdBanner, WidgetZone = middle, DisplayOrder = 45 },
            new PromoItem { Label = "Sponsored", Eyebrow = "Accessories", Title = "Finish the look", Text = "Bags, belts and more to pair with your new fits.", CtaText = "Shop accessories", CategoryId = Cat("Accessories"), Theme = "mint" });

        await AddAsync(new PromoSection { Name = "Phones shelf", SectionType = PromoSectionType.CategoryShelf, WidgetZone = middle, DisplayOrder = 50, Title = "Phones & accessories", Subtitle = "The latest devices, ready to ship.", CategoryId = Cat("Cell phones"), MaxProducts = 10 });

        return true;
    }

    /// <summary>
    /// Adds the data the plugin needs to work. No promotions are added, so the stock home page
    /// stays as it is until staff add or publish some.
    /// </summary>
    public async Task InstallRequiredDataAsync()
    {
        await _settingService.SaveSettingAsync(new HomepagePromosSettings { HideDefaultSlider = true, ShowDealsFirst = true });
        await InstallLocalesAsync();
    }

    /// <summary>
    /// Adds or updates the plugin's text resources (also run when the plugin is updated)
    /// </summary>
    public async Task InstallLocalesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Widgets.HomepagePromos"] = "Homepage promotions",
            ["Plugins.Widgets.HomepagePromos.AddSection"] = "Add section",
            ["Plugins.Widgets.HomepagePromos.BackToList"] = "back to homepage promotions",
            ["Plugins.Widgets.HomepagePromos.EditSection"] = "Edit promo section",
            ["Plugins.Widgets.HomepagePromos.Section.Added"] = "The section has been added. Publish to show it on the home page.",
            ["Plugins.Widgets.HomepagePromos.Section.Updated"] = "The section has been saved. Publish to show the change on the home page.",
            ["Plugins.Widgets.HomepagePromos.Section.Deleted"] = "The section has been deleted. Publish to remove it from the home page.",
            ["Plugins.Widgets.HomepagePromos.Section.Info"] = "Section settings",
            ["Plugins.Widgets.HomepagePromos.Section.Items"] = "Cards",
            ["Plugins.Widgets.HomepagePromos.Section.Items.SaveFirst"] = "Save the section before adding cards.",
            ["Plugins.Widgets.HomepagePromos.Section.Items.NotUsed"] = "This section type fills itself automatically (with products, deals or reviews), so it has no cards.",
            ["Plugins.Widgets.HomepagePromos.Section.Items.EventBannerHint"] = "The first card is the main banner; the second (optional) is the smaller \"coming next\" card. Pick each card's colour separately.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Name"] = "Name",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Name.Hint"] = "A name to find this section in the admin area. Customers don't see it.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Name.Required"] = "Name is required.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.SectionType"] = "Type",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.SectionType.Hint"] = "What kind of block this section shows.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Title"] = "Heading",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Title.Hint"] = "Heading shown above a shelf or tile grid.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Subtitle"] = "Subheading",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Subtitle.Hint"] = "Short line shown under the heading.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.ViewAllUrl"] = "\"View all\" link",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.ViewAllUrl.Hint"] = "Where the shelf's \"View all\" link goes. Category shelves link to their category automatically.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId"] = "Category",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId.Hint"] = "The category whose products fill this shelf.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId.Required"] = "Choose a category for a category shelf.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.MaxProducts"] = "Maximum products",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.MaxProducts.Hint"] = "The most products the shelf shows (for customer reviews: the most reviews).",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.WidgetZone"] = "Position on page",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.WidgetZone.Hint"] = "Where on the home page the section appears.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.DisplayOrder"] = "Display order",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.DisplayOrder.Hint"] = "Order among sections in the same position. Lower numbers show first.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Published"] = "Active",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Published.Hint"] = "Untick to hide the section without deleting it. Takes effect when you publish.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.StartDate"] = "Show from",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.StartDate.Hint"] = "Optional. The section stays hidden until this date and time.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.EndDate"] = "Show until",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.EndDate.Hint"] = "Optional. The section hides itself after this date and time.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.EndDate.AfterStart"] = "\"Show until\" must be after \"Show from\".",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.LimitedToStores"] = "Limited to stores",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.LimitedToStores.Hint"] = "Show the section only in these stores. Leave empty for every store.",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.ItemCount"] = "Cards",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.Schedule"] = "Schedule",
            ["Plugins.Widgets.HomepagePromos.Item.AddNew"] = "Add card",
            ["Plugins.Widgets.HomepagePromos.Item.Edit"] = "Edit card",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Eyebrow"] = "Small text above title",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Eyebrow.Hint"] = "Short line above the headline, e.g. \"New season\".",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Title"] = "Headline",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Title.Hint"] = "The main text of the card.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Title.Required"] = "Headline is required.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Text"] = "Supporting text",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Text.Hint"] = "Optional sentence under the headline.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.CtaText"] = "Button text",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.CtaText.Hint"] = "Text on the card's button, e.g. \"Shop now\".",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.CategoryId"] = "Category",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.CategoryId.Hint"] = "The card links to this category and uses its picture when you don't upload one.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Url"] = "Custom link",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Url.Hint"] = "Optional. Overrides the category link, e.g. /newproducts or a full URL.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Url.Required"] = "Choose a category or enter a custom link.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureId"] = "Picture",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureId.Hint"] = "Optional. Uses the category picture when empty.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Theme"] = "Colour",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Theme.Hint"] = "Background colour of the card. \"Store colour\", \"Store dark\" and \"Store tint\" follow Theme colors, so they change when the store's colours change; the others always stay the same.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgePrefix"] = "Badge small text",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgePrefix.Hint"] = "Small text on the savings badge, e.g. \"Save up to\".",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgeValue"] = "Badge value",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgeValue.Hint"] = "Big number on the badge, e.g. \"30\". Leave empty for no badge.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgeSuffix"] = "Badge suffix",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.BadgeSuffix.Hint"] = "Text after the value, e.g. \"%\" or \"% off\".",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Label"] = "Label",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Label.Hint"] = "Ad banners: corner label such as \"Sponsored\". Event banners: the tilted badge text, e.g. \"Weekend Sale\".",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.IsLarge"] = "Large tile",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.IsLarge.Hint"] = "Make this tile twice as wide and tall.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureFillsCard"] = "Picture fills the card",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureFillsCard.Hint"] = "Show the picture across the whole card, behind the text, instead of in a small framed box. Use a picture designed for the card: keep the top left plain for the text, and pick a colour theme whose text colour reads well on the picture.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureFillsCard.HeroSize"] = "Picture size when it fills the card: 1200 x 1000 pixels. Keep the product in the middle and the top left plain for the text.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureFillsCard.TileSize"] = "Picture size when it fills the card: 1200 x 900 pixels. Keep the product in the middle and the top left plain for the text.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.DisplayOrder"] = "Display order",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.DisplayOrder.Hint"] = "Lower numbers show first.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Link"] = "Links to",
            ["Plugins.Widgets.HomepagePromos.Publish"] = "Publish",
            ["Plugins.Widgets.HomepagePromos.Publish.Note"] = "Change note (optional)",
            ["Plugins.Widgets.HomepagePromos.Publish.Confirm"] = "Publish the draft? Customers will see these promotions straight away.",
            ["Plugins.Widgets.HomepagePromos.Publish.Done"] = "Version {0} is live.",
            ["Plugins.Widgets.HomepagePromos.Publish.NothingToPublish"] = "There are no unpublished changes.",
            ["Plugins.Widgets.HomepagePromos.Preview"] = "Preview draft",
            ["Plugins.Widgets.HomepagePromos.Status.Live"] = "Live: version {0}, published {1} by {2}.",
            ["Plugins.Widgets.HomepagePromos.Status.NeverPublished"] = "Nothing has been published yet. Customers don't see any promotions.",
            ["Plugins.Widgets.HomepagePromos.Status.Unpublished"] = "You have unpublished changes. Preview them, then publish when ready.",
            ["Plugins.Widgets.HomepagePromos.Status.UpToDate"] = "The home page shows the latest draft.",
            ["Plugins.Widgets.HomepagePromos.History"] = "Publish history",
            ["Plugins.Widgets.HomepagePromos.History.Version"] = "Version",
            ["Plugins.Widgets.HomepagePromos.History.PublishedOn"] = "Published on",
            ["Plugins.Widgets.HomepagePromos.History.PublishedBy"] = "Published by",
            ["Plugins.Widgets.HomepagePromos.History.Note"] = "Note",
            ["Plugins.Widgets.HomepagePromos.History.Sections"] = "Sections",
            ["Plugins.Widgets.HomepagePromos.History.Republish"] = "Make live again",
            ["Plugins.Widgets.HomepagePromos.History.Republish.Confirm"] = "Make this version live again? The draft is not changed.",
            ["Plugins.Widgets.HomepagePromos.History.Republished"] = "Version {0} is live again (saved as version {1}).",
            ["Plugins.Widgets.HomepagePromos.Configuration.HideDefaultSlider"] = "Hide the stock image slider",
            ["Plugins.Widgets.HomepagePromos.Configuration.HideDefaultSlider.Hint"] = "Hide the stock home page image slider while a main banner or hero carousel is showing, so the page doesn't have two banners at the top. With neither published, the stock slider shows as usual.",
            ["Plugins.Widgets.HomepagePromos.Configuration.ShowDealsFirst"] = "Show deals first",
            ["Plugins.Widgets.HomepagePromos.Configuration.ShowDealsFirst.Hint"] = "Put products with a crossed-out old price, or an active discount that needs no coupon, first in the home page products block and in every category. The rest keep their order after the deals. Updates when a product or discount is saved, and every hour for dated discounts.",
            ["Plugins.Widgets.HomepagePromos.Configuration.ManageLink"] = "Manage promotions",
            ["Plugins.Widgets.HomepagePromos.PreviewRibbon"] = "Draft preview. Customers see the published version.",
            ["Plugins.Widgets.HomepagePromos.ViewAll"] = "View all",
            ["Plugins.Widgets.HomepagePromos.ShopNow"] = "Shop now",
            ["Plugins.Widgets.HomepagePromos.ScrollLeft"] = "Scroll left",
            ["Plugins.Widgets.HomepagePromos.ScrollRight"] = "Scroll right",
            ["Plugins.Widgets.HomepagePromos.SectionType.HeroCarousel"] = "Hero carousel",
            ["Plugins.Widgets.HomepagePromos.SectionType.EventBanner"] = "Event banner",
            ["Plugins.Widgets.HomepagePromos.SectionType.DealShelf"] = "Deal shelf (products on sale)",
            ["Plugins.Widgets.HomepagePromos.SectionType.CategoryShelf"] = "Category shelf",
            ["Plugins.Widgets.HomepagePromos.SectionType.PromoMosaic"] = "Promo tiles",
            ["Plugins.Widgets.HomepagePromos.SectionType.AdBanner"] = "Ad banner",
            ["Plugins.Widgets.HomepagePromos.SectionType.CustomerReviews"] = "Customer reviews (approved 4-5 star product reviews)",
            ["Plugins.Widgets.HomepagePromos.SectionType.FlashSale"] = "Flash sale (timed deals with stock count)",
            ["Plugins.Widgets.HomepagePromos.Section.Fields.CategoryId.FlashSaleHint"] = "Flash sale: the category holding the deal products. It can be hidden from menus. A product shows as a deal while it has an active \"Assigned to products\" discount with an end date; the timer starts at the later of the discount start and the product's \"Available start date\".",
            ["Plugins.Widgets.HomepagePromos.Flash.DefaultTitle"] = "Flash deals",
            ["Plugins.Widgets.HomepagePromos.Flash.EndsIn"] = "Ends in",
            ["Plugins.Widgets.HomepagePromos.Flash.StartsIn"] = "Starts in",
            ["Plugins.Widgets.HomepagePromos.Flash.Badge"] = "Flash deal",
            ["Plugins.Widgets.HomepagePromos.Flash.OnlyLeft"] = "Only {0} left",
            ["Plugins.Widgets.HomepagePromos.Flash.SoldOut"] = "Sold out",
            ["Plugins.Widgets.HomepagePromos.Flash.Off"] = "-{0}%",
            ["Plugins.Widgets.HomepagePromos.Flash.PriceHidden"] = "Price revealed at launch",
            ["Plugins.Widgets.HomepagePromos.Flash.Grab"] = "Grab it",
            ["Plugins.Widgets.HomepagePromos.Flash.SignIn"] = "Sign in to grab it",
            ["Plugins.Widgets.HomepagePromos.Flash.Claimed"] = "You've claimed this deal",
            ["Plugins.Widgets.HomepagePromos.Flash.NotEligible"] = "Not available for your account",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.Live"] = "Flash deal: {0} instead of {1}.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.SignIn"] = "Sign in to get the flash price of {0}. One per customer.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.Claimed"] = "You've already claimed this flash deal. It's limited to one per customer.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.NotEligible"] = "This flash deal isn't available for your account.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.SoldOut"] = "This flash deal has sold out. Unpaid orders are released after 15 minutes, so check back soon.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.Upcoming"] = "Flash deal starting soon.",
            ["Plugins.Widgets.HomepagePromos.Flash.Product.OnePerCustomer"] = "One per customer. Pay within 15 minutes to keep it.",
            ["Plugins.Widgets.HomepagePromos.Reviews.DefaultTitle"] = "What our customers say",
            ["Plugins.Widgets.HomepagePromos.Reviews.Rating"] = "Rated {0} out of 5",
            ["Plugins.Widgets.HomepagePromos.Zone.home_page_top"] = "Top of page",
            ["Plugins.Widgets.HomepagePromos.Zone.home_page_before_categories"] = "Before category circles",
            ["Plugins.Widgets.HomepagePromos.Zone.home_page_before_products"] = "After category circles",
            ["Plugins.Widgets.HomepagePromos.Zone.home_page_before_best_sellers"] = "Before best sellers",
            ["Plugins.Widgets.HomepagePromos.Zone.home_page_bottom"] = "Bottom of page",
            ["Plugins.Widgets.HomepagePromos.Theme.blue"] = "Store colour (from Theme colors)",
            ["Plugins.Widgets.HomepagePromos.Theme.bright"] = "Bright blue (always)",
            ["Plugins.Widgets.HomepagePromos.Theme.navy"] = "Store dark (Theme colors headings)",
            ["Plugins.Widgets.HomepagePromos.Theme.yellow"] = "Yellow",
            ["Plugins.Widgets.HomepagePromos.Theme.sky"] = "Store tint (pale Theme colors)",
            ["Plugins.Widgets.HomepagePromos.Theme.mint"] = "Mint",
            ["Plugins.Widgets.HomepagePromos.Theme.blush"] = "Blush",
            ["Plugins.Widgets.HomepagePromos.Theme.light"] = "Light grey",
            ["Security.Permission.HomepagePromos.View"] = "Admin area. Homepage promotions. View",
            ["Security.Permission.HomepagePromos.Manage"] = "Admin area. Homepage promotions. Create, edit, delete",
            ["Security.Permission.HomepagePromos.Publish"] = "Admin area. Homepage promotions. Publish",
            ["Plugins.Widgets.HomepagePromos.SectionType.MainBanner"] = "Main banner (uploaded images)",
            ["Plugins.Widgets.HomepagePromos.Section.Items.MainBannerHint"] = "Each card is one banner image. Add more than one and they rotate as slides.",
            ["Plugins.Widgets.HomepagePromos.Item.MainBannerHint"] = "Upload a finished banner image. Put any text you want customers to read into the image itself.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.Title.MainBannerHint"] = "Describe the banner, e.g. \"Summer sale, up to 40% off\". Screen readers and search engines use this; it isn't shown on the page.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureId.MainBannerHint"] = "Use 1600 x 500 pixels. The banner is always this wide 16:5 shape, so other sizes are trimmed to fit (from the centre).",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.PictureId.Required"] = "Upload a banner image.",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.MobilePictureId"] = "Phone picture",
            ["Plugins.Widgets.HomepagePromos.Item.Fields.MobilePictureId.Hint"] = "Optional; use 800 x 600 pixels. Used only when every slide in the banner has one: phones then show these taller 4:3 pictures. Otherwise phones show the main pictures.",
            ["Plugins.Widgets.HomepagePromos.Banner.Label"] = "Main banner",
            ["Plugins.Widgets.HomepagePromos.Banner.GoTo"] = "Show banner {0}",
            ["Plugins.Widgets.HomepagePromos.Banner.Pause"] = "Pause slideshow",
            ["Plugins.Widgets.HomepagePromos.Banner.Play"] = "Play slideshow",
            ["Plugins.Widgets.HomepagePromos.Samples.Title"] = "Start with sample promotions?",
            ["Plugins.Widgets.HomepagePromos.Samples.Text"] = "Add a ready-made set of promotions (hero carousel, sale banner, deal and category shelves, promo tiles) to the draft. You can edit or delete any of them, and customers see nothing until you publish.",
            ["Plugins.Widgets.HomepagePromos.Samples.Add"] = "Add sample promotions",
            ["Plugins.Widgets.HomepagePromos.Samples.Added"] = "Sample promotions have been added to the draft. Preview them, then publish when ready.",
            ["Plugins.Widgets.HomepagePromos.Samples.OrStart"] = "Or start from scratch with \"Add section\"."
        });
    }

    /// <summary>
    /// Removes the data added in <see cref="InstallRequiredDataAsync"/>
    /// </summary>
    public async Task UninstallRequiredDataAsync()
    {
        await _settingService.DeleteSettingAsync<HomepagePromosSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Widgets.HomepagePromos");
        await _localizationService.DeleteLocaleResourcesAsync("Security.Permission.HomepagePromos");
        await _permissionRepository.DeleteAsync(record => record.SystemName.StartsWith("HomepagePromos."));
    }

    #endregion
}
