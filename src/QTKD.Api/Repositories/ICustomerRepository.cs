using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface ICustomerRepository
{
    Task<List<Customer>> GetAllAsync();
    Task<Customer?> GetByIdAsync(int id);
    Task<Customer?> GetByIdTrackedAsync(int id);
    Task<bool> ExistsByCodeAsync(string customerCode, int? excludeId = null);
    Task AddAsync(Customer customer);
    Task SaveChangesAsync();
}
