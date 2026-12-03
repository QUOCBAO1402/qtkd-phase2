using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly QtkdDbContext db;

    public CustomerRepository(QtkdDbContext db)
    {
        this.db = db;
    }

    public Task<List<Customer>> GetAllAsync()
    {
        return db.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Id)
            .ToListAsync();
    }

    public Task<Customer?> GetByIdAsync(int id)
    {
        return db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(customer => customer.Id == id);
    }

    public Task<Customer?> GetByIdTrackedAsync(int id)
    {
        return db.Customers
            .FirstOrDefaultAsync(customer => customer.Id == id);
    }

    public Task<bool> ExistsByCodeAsync(string customerCode, int? excludeId = null)
    {
        string normalized = customerCode.Trim().ToLower();
        return db.Customers.AnyAsync(c =>
            c.CustomerCode.ToLower() == normalized &&
            (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public async Task AddAsync(Customer customer)
    {
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
    }

    public Task SaveChangesAsync()
    {
        return db.SaveChangesAsync();
    }
}
