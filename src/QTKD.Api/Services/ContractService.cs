using QTKD.Api.DTOs;
using QTKD.Api.Exceptions;
using QTKD.Api.Models;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class ContractService : IContractService
{
    private readonly IContractRepository contractRepository;
    private readonly ICustomerRepository customerRepository;

    public ContractService(IContractRepository contractRepository, ICustomerRepository customerRepository)
    {
        this.contractRepository = contractRepository;
        this.customerRepository = customerRepository;
    }

    public async Task<List<ContractResponse>> GetAllAsync()
    {
        List<Contract> contracts = await contractRepository.GetAllAsync();
        return contracts.Select(ToResponse).ToList();
    }

    public async Task<ContractResponse?> GetByIdAsync(int id)
    {
        Contract? contract = await contractRepository.GetByIdAsync(id);
        return contract == null ? null : ToResponse(contract);
    }

    public async Task<ContractResponse> CreateAsync(CreateContractRequest input)
    {
        string requestedStatus = string.IsNullOrWhiteSpace(input.Status)
            ? ContractStatuses.Draft
            : input.Status.Trim();

        // CTR-03: Cam tao thang hop dong o trang thai Approved
        if (string.Equals(requestedStatus, ContractStatuses.Approved, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(
                "CTR_03_DIRECT_APPROVAL_FORBIDDEN",
                "Theo CTR-03, không được tạo hoặc chuyển trực tiếp hợp đồng sang trạng thái Approved. Hợp đồng phải khởi tạo ở Draft và đi qua quy trình gửi duyệt.");
        }

        if (!string.Equals(requestedStatus, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException(
                "INVALID_INITIAL_STATUS",
                "Trạng thái khởi tạo hợp đồng không hợp lệ.",
                new[] { "Hợp đồng mới chỉ được tạo ở trạng thái Draft." });
        }

        ValidateBaseFields(input.ContractNo, input.StartDate, input.EndDate, input.Value);

        string contractNo = input.ContractNo.Trim();
        if (await contractRepository.ExistsByContractNoAsync(contractNo))
        {
            throw new ConflictException(
                "DUPLICATE_CONTRACT_NO",
                $"Số hợp đồng '{contractNo}' đã tồn tại trong hệ thống.");
        }

        Customer customer = await ValidateActiveCustomerAsync(input.CustomerId);

        Contract contract = new()
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            Value = input.Value,
            PaymentTerms = NormalizeOptionalText(input.PaymentTerms),
            ServiceTerms = NormalizeOptionalText(input.ServiceTerms),
            AttachmentUrl = NormalizeOptionalText(input.AttachmentUrl),
            Status = ContractStatuses.Draft
        };

        await contractRepository.AddAsync(contract);
        contract.Customer = customer;
        return ToResponse(contract);
    }

    public async Task<ContractResponse> UpdateAsync(int id, UpdateContractRequest input)
    {
        Contract? contract = await contractRepository.GetByIdTrackedAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng có Id = {id}.");
        }

        // CTR-01: Chi cho phep sua hop dong o Draft hoac RevisionRequested
        if (!ContractBusinessRules.CanEdit(contract.Status))
        {
            throw new ConflictException(
                "CTR_01_INVALID_STATUS",
                $"Theo CTR-01, không được chỉnh sửa hợp đồng đang ở trạng thái '{contract.Status}'. Chỉ được sửa khi hợp đồng ở trạng thái Draft hoặc RevisionRequested.");
        }

        // CTR-03: Chan client doi trang thai truc tiep qua PUT
        if (!string.IsNullOrWhiteSpace(input.Status))
        {
            string requestedStatus = input.Status.Trim();
            if (!string.Equals(requestedStatus, contract.Status, StringComparison.OrdinalIgnoreCase))
            {
                if (ContractBusinessRules.IsDirectDraftToApproved(contract.Status, requestedStatus))
                {
                    throw new ConflictException(
                        "CTR_03_DIRECT_APPROVAL_FORBIDDEN",
                        "Theo CTR-03, không được chuyển trực tiếp hợp đồng từ Draft sang Approved. Vui lòng sử dụng POST /api/contracts/{id}/submit để gửi trình duyệt.");
                }

                throw new ConflictException(
                    "INVALID_STATUS_TRANSITION",
                    $"Không thể tự ý đổi trạng thái từ '{contract.Status}' sang '{requestedStatus}' qua API cập nhật. Trạng thái chỉ thay đổi theo luồng nghiệp vụ.");
            }
        }

        ValidateBaseFields(input.ContractNo, input.StartDate, input.EndDate, input.Value);

        string contractNo = input.ContractNo.Trim();
        if (await contractRepository.ExistsByContractNoAsync(contractNo, excludeId: id))
        {
            throw new ConflictException(
                "DUPLICATE_CONTRACT_NO",
                $"Số hợp đồng '{contractNo}' đã được sử dụng bởi hợp đồng khác.");
        }

        Customer customer = await ValidateActiveCustomerAsync(input.CustomerId);

        contract.ContractNo = contractNo;
        contract.CustomerId = customer.Id;
        contract.StartDate = input.StartDate;
        contract.EndDate = input.EndDate;
        contract.Value = input.Value;
        contract.PaymentTerms = NormalizeOptionalText(input.PaymentTerms);
        contract.ServiceTerms = NormalizeOptionalText(input.ServiceTerms);
        contract.AttachmentUrl = NormalizeOptionalText(input.AttachmentUrl);

        await contractRepository.SaveChangesAsync();
        contract.Customer = customer;
        return ToResponse(contract);
    }

    public async Task<SubmitContractResponse> SubmitAsync(
        int id,
        SubmitContractRequest? request,
        string? idempotencyKey,
        string? userRole)
    {
        // AC01: Kiem tra quyen gui duyet qua header X-User-Role
        if (!ContractBusinessRules.CanSubmitRole(userRole))
        {
            throw new ForbiddenException(
                "UNAUTHORIZED_SUBMIT",
                $"Vai trò '{userRole?.Trim()}' không có quyền gửi hợp đồng trình duyệt. Chỉ SalesStaff được phép thực hiện.");
        }

        Contract? contract = await contractRepository.GetByIdTrackedAsync(id);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng có Id = {id}.");
        }

        string? normalizedKey = NormalizeOptionalText(idempotencyKey);

        // AC05: Neu gui lap cung Idempotency-Key thi tra ket qua cu, khong tao ban ghi trung
        if (normalizedKey != null)
        {
            ContractSubmission? existingSubmission = contract.Submissions
                .FirstOrDefault(s => string.Equals(s.IdempotencyKey, normalizedKey, StringComparison.Ordinal));

            if (existingSubmission != null)
            {
                return new SubmitContractResponse
                {
                    ContractId = contract.Id,
                    ContractNo = contract.ContractNo,
                    Status = contract.Status,
                    ApprovalId = existingSubmission.ApprovalId,
                    SubmittedAt = existingSubmission.SubmittedAt,
                    IsDuplicate = true,
                    Message = "Yêu cầu gửi trình duyệt với Idempotency-Key này đã được xử lý trước đó; không tạo thêm yêu cầu phê duyệt mới."
                };
            }
        }

        // AC02 & AC05: Hop dong da o PendingApproval thi tu choi gui lap
        if (string.Equals(contract.Status, ContractStatuses.PendingApproval, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(
                "CONTRACT_ALREADY_SUBMITTED",
                $"Hợp đồng '{contract.ContractNo}' đã được gửi trình duyệt (PendingApproval). Không thể tạo thêm lượt trình duyệt trùng lặp.");
        }

        // AC02: Chi gui duyet khi hop dong dang o Draft
        if (!ContractBusinessRules.CanSubmitState(contract.Status))
        {
            throw new ConflictException(
                "CONTRACT_INVALID_STATE",
                $"Không thể gửi trình duyệt hợp đồng đang ở trạng thái '{contract.Status}'. Chỉ được gửi khi hợp đồng ở trạng thái Draft.");
        }

        // AC03 & CTR-02: Kiem tra du khach hang Active, ngay hieu luc, gia tri, noi dung va tep bat buoc
        List<string> unmetConditions = ContractBusinessRules.ValidateCtr02ForSubmit(contract);
        if (unmetConditions.Count > 0)
        {
            throw new ValidationException(
                "CTR_02_UNMET",
                "Hợp đồng chưa đủ điều kiện gửi trình duyệt theo quy tắc CTR-02. Trạng thái hợp đồng vẫn giữ nguyên là Draft.",
                unmetConditions);
        }

        // AC04 & CTR-03: Doi sang PendingApproval va luu ban ghi mo phong phe duyet
        DateTime now = DateTime.UtcNow;
        string normalizedRole = string.IsNullOrWhiteSpace(userRole) ? "SalesStaff" : userRole.Trim();
        string approvalId = $"APR-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        contract.Status = ContractStatuses.PendingApproval;
        contract.SubmittedAt = now;

        ContractSubmission submission = new()
        {
            ApprovalId = approvalId,
            ContractId = contract.Id,
            IdempotencyKey = normalizedKey,
            Comment = NormalizeOptionalText(request?.Comment),
            SubmittedBy = normalizedRole,
            FromStatus = ContractStatuses.Draft,
            ToStatus = ContractStatuses.PendingApproval,
            SubmittedAt = now
        };

        await contractRepository.AddSubmissionAndSaveAsync(submission);

        return new SubmitContractResponse
        {
            ContractId = contract.Id,
            ContractNo = contract.ContractNo,
            Status = contract.Status,
            ApprovalId = submission.ApprovalId,
            SubmittedAt = submission.SubmittedAt,
            IsDuplicate = false,
            Message = "Đã gửi hợp đồng trình duyệt thành công. Trạng thái chuyển từ Draft sang PendingApproval (mô phỏng khởi tạo luồng phê duyệt)."
        };
    }

    public async Task<List<ContractSubmissionResponse>> GetSubmissionsAsync(int contractId)
    {
        Contract? contract = await contractRepository.GetByIdAsync(contractId);
        if (contract == null)
        {
            throw new NotFoundException($"Không tìm thấy hợp đồng có Id = {contractId}.");
        }

        List<ContractSubmission> submissions = await contractRepository.GetSubmissionsByContractIdAsync(contractId);
        return submissions.Select(s => new ContractSubmissionResponse
        {
            Id = s.Id,
            ApprovalId = s.ApprovalId,
            ContractId = s.ContractId,
            IdempotencyKey = s.IdempotencyKey,
            Comment = s.Comment,
            SubmittedBy = s.SubmittedBy,
            FromStatus = s.FromStatus,
            ToStatus = s.ToStatus,
            SubmittedAt = s.SubmittedAt
        }).ToList();
    }

    private static void ValidateBaseFields(string contractNo, DateOnly startDate, DateOnly endDate, decimal value)
    {
        List<string> errors = new();

        if (string.IsNullOrWhiteSpace(contractNo))
        {
            errors.Add("Số hợp đồng (ContractNo) không được để trống.");
        }

        if (startDate == default || endDate == default)
        {
            errors.Add("Ngày hiệu lực hợp đồng (StartDate và EndDate) không được để trống.");
        }
        else if (startDate > endDate)
        {
            errors.Add("Ngày bắt đầu (StartDate) phải nhỏ hơn hoặc bằng ngày kết thúc (EndDate).");
        }

        if (value < 0)
        {
            errors.Add("Giá trị hợp đồng (Value) không được âm.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(
                "CONTRACT_VALIDATION_ERROR",
                "Thông tin hợp đồng chưa hợp lệ.",
                errors);
        }
    }

    private async Task<Customer> ValidateActiveCustomerAsync(int customerId)
    {
        Customer? customer = await customerRepository.GetByIdAsync(customerId);
        if (customer == null)
        {
            throw new ValidationException(
                "INVALID_CUSTOMER",
                "Khách hàng được tham chiếu không tồn tại.",
                new[] { $"Không tìm thấy khách hàng có Id = {customerId}." });
        }

        if (!string.Equals(customer.Status, CustomerStatuses.Active, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException(
                "INACTIVE_CUSTOMER",
                "Khách hàng được tham chiếu đang không hoạt động.",
                new[] { $"Khách hàng '{customer.Name}' đang ở trạng thái '{customer.Status}', chỉ được gắn khách hàng Active." });
        }

        return customer;
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static ContractResponse ToResponse(Contract contract)
    {
        return new ContractResponse
        {
            Id = contract.Id,
            ContractNo = contract.ContractNo,
            CustomerId = contract.CustomerId,
            CustomerName = contract.Customer?.Name ?? string.Empty,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            Value = contract.Value,
            PaymentTerms = contract.PaymentTerms,
            ServiceTerms = contract.ServiceTerms,
            AttachmentUrl = contract.AttachmentUrl,
            Status = contract.Status,
            SubmittedAt = contract.SubmittedAt,
            CreatedAt = contract.CreatedAt
        };
    }
}
