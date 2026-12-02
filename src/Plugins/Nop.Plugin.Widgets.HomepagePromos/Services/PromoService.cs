using Nop.Core;
using Nop.Data;
using Nop.Plugin.Widgets.HomepagePromos.Domain;
using Nop.Services.Stores;

namespace Nop.Plugin.Widgets.HomepagePromos.Services;

/// <summary>
/// Reads and writes the draft promo sections, their cards, and the publication history
/// </summary>
public class PromoService
{
    #region Fields

    private readonly IRepository<PromoItem> _itemRepository;
    private readonly IRepository<PromoPublication> _publicationRepository;
    private readonly IRepository<PromoSection> _sectionRepository;
    private readonly IStoreMappingService _storeMappingService;

    #endregion

    #region Ctor

    public PromoService(IRepository<PromoItem> itemRepository,
        IRepository<PromoPublication> publicationRepository,
        IRepository<PromoSection> sectionRepository,
        IStoreMappingService storeMappingService)
    {
        _itemRepository = itemRepository;
        _publicationRepository = publicationRepository;
        _sectionRepository = sectionRepository;
        _storeMappingService = storeMappingService;
    }

    #endregion

    #region Sections

    public async Task<PromoSection> GetSectionByIdAsync(int id) =>
        await _sectionRepository.GetByIdAsync(id, cache => default);

    /// <summary>
    /// Gets draft sections ordered the way the home page shows them
    /// </summary>
    /// <param name="storeId">Store identifier; 0 to load all</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    public async Task<IPagedList<PromoSection>> GetSectionsAsync(int storeId = 0, int pageIndex = 0, int pageSize = int.MaxValue)
    {
        var query = _sectionRepository.Table;
        if (storeId > 0)
            query = await _storeMappingService.ApplyStoreMapping(query, storeId);

        var zones = HomepagePromosDefaults.WidgetZones.ToList();
        var sections = (await query.ToListAsync())
            .OrderBy(s => zones.IndexOf(s.WidgetZone) is var i and >= 0 ? i : int.MaxValue)
            .ThenBy(s => s.DisplayOrder)
            .ThenBy(s => s.Id)
            .ToList();

        return new PagedList<PromoSection>(sections, pageIndex, pageSize);
    }

    public async Task InsertSectionAsync(PromoSection section)
    {
        section.UpdatedOnUtc = DateTime.UtcNow;
        await _sectionRepository.InsertAsync(section);
    }

    public async Task UpdateSectionAsync(PromoSection section)
    {
        section.UpdatedOnUtc = DateTime.UtcNow;
        await _sectionRepository.UpdateAsync(section);
    }

    public async Task DeleteSectionAsync(PromoSection section)
    {
        await _itemRepository.DeleteAsync(item => item.SectionId == section.Id);
        await _sectionRepository.DeleteAsync(section);
    }

    #endregion

    #region Items

    public async Task<PromoItem> GetItemByIdAsync(int id) =>
        await _itemRepository.GetByIdAsync(id, cache => default);

    public async Task<IList<PromoItem>> GetItemsBySectionIdAsync(int sectionId) =>
        await _itemRepository.Table
            .Where(item => item.SectionId == sectionId)
            .OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id)
            .ToListAsync();

    public async Task InsertItemAsync(PromoItem item)
    {
        await _itemRepository.InsertAsync(item);
        await TouchSectionAsync(item.SectionId);
    }

    public async Task UpdateItemAsync(PromoItem item)
    {
        await _itemRepository.UpdateAsync(item);
        await TouchSectionAsync(item.SectionId);
    }

    public async Task DeleteItemAsync(PromoItem item)
    {
        await _itemRepository.DeleteAsync(item);
        await TouchSectionAsync(item.SectionId);
    }

    private async Task TouchSectionAsync(int sectionId)
    {
        if (await GetSectionByIdAsync(sectionId) is PromoSection section)
            await UpdateSectionAsync(section);
    }

    #endregion

    #region Publications

    public async Task<PromoPublication> GetPublicationByIdAsync(int id) =>
        await _publicationRepository.GetByIdAsync(id, cache => default);

    public async Task<PromoPublication> GetLatestPublicationAsync() =>
        await _publicationRepository.Table.OrderByDescending(p => p.Version).FirstOrDefaultAsync();

    public async Task<IPagedList<PromoPublication>> GetPublicationsAsync(int pageIndex = 0, int pageSize = int.MaxValue) =>
        await _publicationRepository.Table.OrderByDescending(p => p.Version).ToPagedListAsync(pageIndex, pageSize);

    public async Task InsertPublicationAsync(PromoPublication publication) =>
        await _publicationRepository.InsertAsync(publication);

    #endregion
}
