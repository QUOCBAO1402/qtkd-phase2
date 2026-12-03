using QTKD.Api.Models;

namespace QTKD.Api.DTOs;

public class CreatePriceListRequest
{
    public string Name { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Status { get; set; } = PriceListStatuses.Effective;
}

public class CreatePriceItemRequest
{
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}
