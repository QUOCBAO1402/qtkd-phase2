using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public class ContractRepository : IContractRepository
{
    private readonly QtkdDbContext db;

    public ContractRepository(QtkdDbContext db)
    {
        this.db = db;
    }

    public Task<List<Contract>> GetAllAsync()
    {
        return db.Contracts
            .AsNoTracking()
            .Include(contract => contract.Customer)
            .OrderBy(contract => contract.Id)
            .ToListAsync();
    }

    public Task<Contract?> GetByIdAsync(int id)
    {
        return db.Contracts
            .AsNoTracking()
            .Include(contract => contract.Customer)
            .FirstOrDefaultAsync(contract => contract.Id == id);
    }

    public Task<Contract?> GetByIdTrackedAsync(int id)
    {
        return db.Contracts
            .Include(contract => contract.Customer)
            .Include(contract => contract.Submissions)
            .FirstOrDefaultAsync(contract => contract.Id == id);
    }

    public Task<bool> ExistsByContractNoAsync(string contractNo, int? excludeId = null)
    {
        string normalized = contractNo.Trim().ToLower();
        return db.Contracts.AnyAsync(c =>
            c.ContractNo.ToLower() == normalized &&
            (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public Task<List<ContractSubmission>> GetSubmissionsByContractIdAsync(int contractId)
    {
        return db.ContractSubmissions
            .AsNoTracking()
            .Where(s => s.ContractId == contractId)
            .OrderByDescending(s => s.SubmittedAt)
            .ThenByDescending(s => s.Id)
            .ToListAsync();
    }

    public async Task AddAsync(Contract contract)
    {
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();
    }

    public async Task AddSubmissionAndSaveAsync(ContractSubmission submission)
    {
        db.ContractSubmissions.Add(submission);
        await db.SaveChangesAsync();
    }

    public Task SaveChangesAsync()
    {
        return db.SaveChangesAsync();
    }
}
