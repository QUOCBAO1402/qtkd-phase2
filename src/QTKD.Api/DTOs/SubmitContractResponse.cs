namespace QTKD.Api.DTOs;

public class SubmitContractResponse
{
    public int ContractId { get; set; }
    public string ContractNo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ApprovalId { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public bool IsDuplicate { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ContractSubmissionResponse
{
    public int Id { get; set; }
    public string ApprovalId { get; set; } = string.Empty;
    public int ContractId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? Comment { get; set; }
    public string SubmittedBy { get; set; } = string.Empty;
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}
