using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class PriceListService : IPriceListService
{
    private static readonly HashSet<string> ValidPriceListStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        PriceListStatuses.Draft,
        PriceListStatuses.Effective,
        PriceListStatuses.Expired,
        PriceListStatuses.Superseded
    };

    private readonly IPriceListRepository priceListRepository;
    private readonly ICustomerRepository customerRepository;

    public PriceListService(IPriceListRepository priceListRepository, ICustomerRepository customerRepository)
    {
        this.priceListRepository = priceListRepository;
        this.customerRepository = customerRepository;
    }

    public async Task<List<PriceListResponse>> GetAllAsync()
    {
        List<PriceList> priceLists = await priceListRepository.GetAllAsync();
        return priceLists.Select(ToResponse).ToList();
    }

    public async Task<PriceListResponse?> GetByIdAsync(int id)
    {
        PriceList? priceList = await priceListRepository.GetByIdAsync(id);
        return priceList == null ? null : ToResponse(priceList);
    }

    public async Task<PriceListResponse> CreatePriceListAsync(CreatePriceListRequest input)
    {
        List<string> errors = new();

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            errors.Add("Tên bảng giá (Name) không được để trống.");
        }

        if (input.EndDate.HasValue && input.EffectiveDate > input.EndDate.Value)
        {
            errors.Add("Theo PRC-02, ngày hiệu lực (EffectiveDate) phải nhỏ hơn hoặc bằng ngày kết thúc (EndDate).");
        }

        string status = string.IsNullOrWhiteSpace(input.Status)
            ? PriceListStatuses.Effective
            : input.Status.Trim();

        if (!ValidPriceListStatuses.Contains(status))
        {
            errors.Add("Trạng thái bảng giá không hợp lệ (Draft, Effective, Expired, Superseded).");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("PRICELIST_VALIDATION_ERROR", "Thông tin bảng giá chưa hợp lệ.", errors);
        }

        Customer? customer = null;
        if (input.CustomerId.HasValue)
        {
            customer = await customerRepository.GetByIdAsync(input.CustomerId.Value);
            if (customer == null)
            {
                throw new ValidationException(
                    "INVALID_CUSTOMER",
                    "Khách hàng áp dụng bảng giá không tồn tại.",
                    new[] { $"Không tìm thấy khách hàng có Id = {input.CustomerId.Value}." });
            }

            if (!string.Equals(customer.Status, CustomerStatuses.Active, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    "INACTIVE_CUSTOMER",
                    "Không thể gắn bảng giá cho khách hàng đang ngừng hoạt động.",
                    new[] { $"Khách hàng '{customer.Name}' đang ở trạng thái '{customer.Status}'." });
            }
        }

        PriceList priceList = new()
        {
            Name = input.Name.Trim(),
            CustomerId = input.CustomerId,
            EffectiveDate = input.EffectiveDate,
            EndDate = input.EndDate,
            Status = NormalizePriceListStatus(status)
        };

        await priceListRepository.AddPriceListAsync(priceList);
        priceList.Customer = customer;
        return ToResponse(priceList);
    }

    public async Task<List<PriceItemResponse>> GetItemsAsync(int priceListId)
    {
        if (!await priceListRepository.ExistsAsync(priceListId))
        {
            throw new NotFoundException($"Không tìm thấy bảng giá có Id = {priceListId}.");
        }

        List<PriceItem> items = await priceListRepository.GetItemsByPriceListIdAsync(priceListId);
        return items.Select(ToItemResponse).ToList();
    }

    public async Task<PriceItemResponse> AddItemAsync(int priceListId, CreatePriceItemRequest input)
    {
        if (!await priceListRepository.ExistsAsync(priceListId))
        {
            throw new NotFoundException($"Không tìm thấy bảng giá có Id = {priceListId}.");
        }

        List<string> errors = new();

        if (string.IsNullOrWhiteSpace(input.ServiceCode))
        {
            errors.Add("Mã dịch vụ (ServiceCode) không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(input.ServiceName))
        {
            errors.Add("Tên dịch vụ (ServiceName) không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(input.Unit))
        {
            errors.Add("Đơn vị tính (Unit) không được để trống.");
        }

        if (input.UnitPrice <= 0)
        {
            errors.Add("Đơn giá (UnitPrice) phải lớn hơn 0.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("PRICEITEM_VALIDATION_ERROR", "Thông tin hạng mục bảng giá chưa hợp lệ.", errors);
        }

        string serviceCode = input.ServiceCode.Trim();
        if (await priceListRepository.ExistsServiceCodeAsync(priceListId, serviceCode))
        {
            throw new ConflictException(
                "DUPLICATE_SERVICE_CODE",
                $"Mã dịch vụ '{serviceCode}' đã tồn tại trong bảng giá Id = {priceListId}.");
        }

        PriceItem item = new()
        {
            PriceListId = priceListId,
            ServiceCode = serviceCode,
            ServiceName = input.ServiceName.Trim(),
            Unit = input.Unit.Trim(),
            UnitPrice = input.UnitPrice
        };

        await priceListRepository.AddPriceItemAsync(item);
        return ToItemResponse(item);
    }

    private static string NormalizePriceListStatus(string status)
    {
        if (string.Equals(status, PriceListStatuses.Draft, StringComparison.OrdinalIgnoreCase)) return PriceListStatuses.Draft;
        if (string.Equals(status, PriceListStatuses.Effective, StringComparison.OrdinalIgnoreCase)) return PriceListStatuses.Effective;
        if (string.Equals(status, PriceListStatuses.Expired, StringComparison.OrdinalIgnoreCase)) return PriceListStatuses.Expired;
        return PriceListStatuses.Superseded;
    }

    private static PriceListResponse ToResponse(PriceList priceList)
    {
        return new PriceListResponse
        {
            Id = priceList.Id,
            Name = priceList.Name,
            CustomerId = priceList.CustomerId,
            CustomerName = priceList.Customer?.Name,
            EffectiveDate = priceList.EffectiveDate,
            EndDate = priceList.EndDate,
            Status = priceList.Status,
            CreatedAt = priceList.CreatedAt,
            PriceItems = priceList.PriceItems.Select(ToItemResponse).ToList()
        };
    }

    private static PriceItemResponse ToItemResponse(PriceItem item)
    {
        return new PriceItemResponse
        {
            Id = item.Id,
            PriceListId = item.PriceListId,
            ServiceCode = item.ServiceCode,
            ServiceName = item.ServiceName,
            Unit = item.Unit,
            UnitPrice = item.UnitPrice
        };
    }
}
