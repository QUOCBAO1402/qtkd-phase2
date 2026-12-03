using QTKD.Api.Models;

namespace QTKD.Api.DTOs;

public class CustomerRequest
{
    public string CustomerCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Representative { get; set; } = string.Empty;
    public string ContactInfo { get; set; } = string.Empty;
    public string Status { get; set; } = CustomerStatuses.Active;
}
