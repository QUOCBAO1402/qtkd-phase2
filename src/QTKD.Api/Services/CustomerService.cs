using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository repository;

    public CustomerService(ICustomerRepository repository)
    {
        this.repository = repository;
    }

    public async Task<List<CustomerResponse>> GetAllAsync()
    {
        List<Customer> customers = await repository.GetAllAsync();
        return customers.Select(ToResponse).ToList();
    }

    public async Task<CustomerResponse?> GetByIdAsync(int id)
    {
        Customer? customer = await repository.GetByIdAsync(id);
        return customer == null ? null : ToResponse(customer);
    }

    public async Task<CustomerResponse> CreateAsync(CustomerRequest input)
    {
        string normalizedStatus = ValidateRequest(input);
        string customerCode = input.CustomerCode.Trim();

        if (await repository.ExistsByCodeAsync(customerCode))
        {
            throw new ConflictException(
                "DUPLICATE_CUSTOMER_CODE",
                $"Mã khách hàng '{customerCode}' đã tồn tại trong hệ thống.");
        }

        Customer customer = new()
        {
            CustomerCode = customerCode,
            Name = input.Name.Trim(),
            TaxCode = input.TaxCode.Trim(),
            Address = input.Address?.Trim() ?? string.Empty,
            Representative = input.Representative?.Trim() ?? string.Empty,
            ContactInfo = input.ContactInfo?.Trim() ?? string.Empty,
            Status = normalizedStatus
        };

        await repository.AddAsync(customer);
        return ToResponse(customer);
    }

    public async Task<CustomerResponse> UpdateAsync(int id, CustomerRequest input)
    {
        string normalizedStatus = ValidateRequest(input);

        Customer? customer = await repository.GetByIdTrackedAsync(id);
        if (customer == null)
        {
            throw new NotFoundException($"Không tìm thấy khách hàng có Id = {id}.");
        }

        string customerCode = input.CustomerCode.Trim();
        if (await repository.ExistsByCodeAsync(customerCode, excludeId: id))
        {
            throw new ConflictException(
                "DUPLICATE_CUSTOMER_CODE",
                $"Mã khách hàng '{customerCode}' đã được sử dụng bởi khách hàng khác.");
        }

        customer.CustomerCode = customerCode;
        customer.Name = input.Name.Trim();
        customer.TaxCode = input.TaxCode.Trim();
        customer.Address = input.Address?.Trim() ?? string.Empty;
        customer.Representative = input.Representative?.Trim() ?? string.Empty;
        customer.ContactInfo = input.ContactInfo?.Trim() ?? string.Empty;
        customer.Status = normalizedStatus;

        await repository.SaveChangesAsync();
        return ToResponse(customer);
    }

    private static string ValidateRequest(CustomerRequest input)
    {
        List<string> errors = new();

        if (string.IsNullOrWhiteSpace(input.CustomerCode))
        {
            errors.Add("Mã khách hàng (CustomerCode) không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            errors.Add("Tên khách hàng (Name) không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(input.TaxCode))
        {
            errors.Add("Mã số thuế (TaxCode) không được để trống.");
        }

        string status = string.IsNullOrWhiteSpace(input.Status)
            ? CustomerStatuses.Active
            : input.Status.Trim();

        if (string.Equals(status, CustomerStatuses.Active, StringComparison.OrdinalIgnoreCase))
        {
            status = CustomerStatuses.Active;
        }
        else if (string.Equals(status, CustomerStatuses.Inactive, StringComparison.OrdinalIgnoreCase))
        {
            status = CustomerStatuses.Inactive;
        }
        else
        {
            errors.Add("Trạng thái khách hàng không hợp lệ (chỉ chấp nhận 'Active' hoặc 'Inactive').");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(
                "CUSTOMER_VALIDATION_ERROR",
                "Thông tin khách hàng chưa hợp lệ.",
                errors);
        }

        return status;
    }

    private static CustomerResponse ToResponse(Customer customer)
    {
        return new CustomerResponse
        {
            Id = customer.Id,
            CustomerCode = customer.CustomerCode,
            Name = customer.Name,
            TaxCode = customer.TaxCode,
            Address = customer.Address,
            Representative = customer.Representative,
            ContactInfo = customer.ContactInfo,
            Status = customer.Status,
            CreatedAt = customer.CreatedAt
        };
    }
}
