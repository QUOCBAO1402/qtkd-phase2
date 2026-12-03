using QTKD.Api.Models;

namespace QTKD.Api.Repositories;

public interface IContractRepository
{
    Task<List<Contract>> GetAllAsync();
    Task<Contract?> GetByIdAsync(int id);
    Task<Contract?> GetByIdTrackedAsync(int id);
    Task<bool> ExistsByContractNoAsync(string contractNo, int? excludeId = null);
    Task<List<ContractSubmission>> GetSubmissionsByContractIdAsync(int contractId);
    Task AddAsync(Contract contract);
    Task AddSubmissionAndSaveAsync(ContractSubmission submission);
    Task SaveChangesAsync();
}
