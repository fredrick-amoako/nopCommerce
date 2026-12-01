using AutoMapper;
using Nop.Core.Infrastructure.Mapper;
using Nop.Plugin.Widgets.HomepagePromos.Admin.Models;
using Nop.Plugin.Widgets.HomepagePromos.Domain;

namespace Nop.Plugin.Widgets.HomepagePromos.Infrastructure;

/// <summary>
/// Represents mapping configuration for plugin models
/// </summary>
public class AutoMapperConfiguration : Profile, IOrderedMapperProfile
{
    public AutoMapperConfiguration()
    {
        CreateMap<PromoSection, PromoSectionModel>()
            .ForMember(model => model.SectionTypeName, options => options.Ignore())
            .ForMember(model => model.WidgetZoneName, options => options.Ignore())
            .ForMember(model => model.ItemCount, options => options.Ignore())
            .ForMember(model => model.Schedule, options => options.Ignore())
            .ForMember(model => model.UsesItems, options => options.Ignore())
            .ForMember(model => model.AvailableSectionTypes, options => options.Ignore())
            .ForMember(model => model.AvailableWidgetZones, options => options.Ignore())
            .ForMember(model => model.AvailableCategories, options => options.Ignore())
            .ForMember(model => model.AvailableStores, options => options.Ignore())
            .ForMember(model => model.SelectedStoreIds, options => options.Ignore())
            .ForMember(model => model.PromoItemSearchModel, options => options.Ignore());
        CreateMap<PromoSectionModel, PromoSection>()
            .ForMember(entity => entity.SectionType, options => options.Ignore())
            .ForMember(entity => entity.LimitedToStores, options => options.Ignore())
            .ForMember(entity => entity.UpdatedOnUtc, options => options.Ignore());

        CreateMap<PromoItem, PromoItemModel>()
            .ForMember(model => model.SectionType, options => options.Ignore())
            .ForMember(model => model.PictureThumbnailUrl, options => options.Ignore())
            .ForMember(model => model.LinkSummary, options => options.Ignore())
            .ForMember(model => model.AvailableCategories, options => options.Ignore())
            .ForMember(model => model.AvailableThemes, options => options.Ignore());
        CreateMap<PromoItemModel, PromoItem>();
    }

    public int Order => 0;
}
