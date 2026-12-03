namespace QTKD.Api.Models;

public class ContractSubmission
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

    public Contract? Contract { get; set; }
}
