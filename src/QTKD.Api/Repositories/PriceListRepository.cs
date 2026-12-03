using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public class PriceListRepository : IPriceListRepository
{
    private readonly QtkdDbContext db;

    public PriceListRepository(QtkdDbContext db)
    {
        this.db = db;
    }

    public Task<List<PriceList>> GetAllAsync()
    {
        return db.PriceLists
            .AsNoTracking()
            .Include(priceList => priceList.Customer)
            .Include(priceList => priceList.PriceItems.OrderBy(item => item.Id))
            .OrderBy(priceList => priceList.Id)
            .ToListAsync();
    }

    public Task<PriceList?> GetByIdAsync(int id)
    {
        return db.PriceLists
            .AsNoTracking()
            .Include(priceList => priceList.Customer)
            .Include(priceList => priceList.PriceItems.OrderBy(item => item.Id))
            .FirstOrDefaultAsync(priceList => priceList.Id == id);
    }

    public Task<bool> ExistsAsync(int id)
    {
        return db.PriceLists.AnyAsync(priceList => priceList.Id == id);
    }

    public Task<List<PriceItem>> GetItemsByPriceListIdAsync(int priceListId)
    {
        return db.PriceItems
            .AsNoTracking()
            .Where(item => item.PriceListId == priceListId)
            .OrderBy(item => item.Id)
            .ToListAsync();
    }

    public Task<bool> ExistsServiceCodeAsync(int priceListId, string serviceCode)
    {
        string normalized = serviceCode.Trim().ToLower();
        return db.PriceItems.AnyAsync(item =>
            item.PriceListId == priceListId &&
            item.ServiceCode.ToLower() == normalized);
    }

    public async Task AddPriceListAsync(PriceList priceList)
    {
        db.PriceLists.Add(priceList);
        await db.SaveChangesAsync();
    }

    public async Task AddPriceItemAsync(PriceItem priceItem)
    {
        db.PriceItems.Add(priceItem);
        await db.SaveChangesAsync();
    }
}
