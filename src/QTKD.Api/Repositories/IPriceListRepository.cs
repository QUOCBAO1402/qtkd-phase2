using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IPriceListRepository
{
    Task<List<PriceList>> GetAllAsync();
    Task<PriceList?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<List<PriceItem>> GetItemsByPriceListIdAsync(int priceListId);
    Task<bool> ExistsServiceCodeAsync(int priceListId, string serviceCode);
    Task AddPriceListAsync(PriceList priceList);
    Task AddPriceItemAsync(PriceItem priceItem);
}
