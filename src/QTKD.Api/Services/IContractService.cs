using QTKD.Api.DTOs;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<List<ContractResponse>> GetAllAsync();
    Task<ContractResponse?> GetByIdAsync(int id);
    Task<ContractResponse> CreateAsync(CreateContractRequest input);
    Task<ContractResponse> UpdateAsync(int id, UpdateContractRequest input);
    Task<SubmitContractResponse> SubmitAsync(int id, SubmitContractRequest? request, string? idempotencyKey, string? userRole);
    Task<List<ContractSubmissionResponse>> GetSubmissionsAsync(int contractId);
}
