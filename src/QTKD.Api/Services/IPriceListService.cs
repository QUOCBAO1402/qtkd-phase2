using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IPriceListService
{
    Task<List<PriceListResponse>> GetAllAsync();
    Task<PriceListResponse?> GetByIdAsync(int id);
    Task<PriceListResponse> CreatePriceListAsync(CreatePriceListRequest input);
    Task<List<PriceItemResponse>> GetItemsAsync(int priceListId);
    Task<PriceItemResponse> AddItemAsync(int priceListId, CreatePriceItemRequest input);
}
