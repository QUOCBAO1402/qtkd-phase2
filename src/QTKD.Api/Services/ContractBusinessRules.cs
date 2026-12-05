using QTKD.Api.Models;

namespace QTKD.Api.Services;

public static class ContractBusinessRules
{
    private static readonly HashSet<string> AllowedSubmitRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "SalesStaff",
        "Admin"
    };

    // AC01: Kiem tra quyen gui hop dong trinh duyet (mo phong qua vai tro)
    public static bool CanSubmitRole(string? role)
    {
        string normalized = string.IsNullOrWhiteSpace(role) ? "SalesStaff" : role.Trim();
        return AllowedSubmitRoles.Contains(normalized);
    }

    // CTR-01: Chi cho phep sua hop dong o trang thai Draft hoac RevisionRequested
    public static bool CanEdit(string status)
    {
        return string.Equals(status, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, ContractStatuses.RevisionRequested, StringComparison.OrdinalIgnoreCase);
    }

    // AC02: Chi gui trinh duyet khi hop dong dang o trang thai Draft
    public static bool CanSubmitState(string status)
    {
        return string.Equals(status, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase);
    }

    // CTR-03: Khong duoc chuyen truc tiep tu Draft sang Approved
    public static bool IsDirectDraftToApproved(string currentStatus, string targetStatus)
    {
        return string.Equals(currentStatus, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase)
            && string.Equals(targetStatus, ContractStatuses.Approved, StringComparison.OrdinalIgnoreCase);
    }

    // CTR-02: Kiem tra dieu kien gui trinh duyet, tra ve danh sach dieu kien con thieu
    public static List<string> ValidateCtr02ForSubmit(Contract contract)
    {
        List<string> unmetConditions = new();

        if (contract.Customer == null)
        {
            unmetConditions.Add("Khách hàng của hợp đồng không tồn tại.");
        }
        else if (!string.Equals(contract.Customer.Status, CustomerStatuses.Active, StringComparison.OrdinalIgnoreCase))
        {
            unmetConditions.Add($"Khách hàng '{contract.Customer.Name}' đang ở trạng thái '{contract.Customer.Status}', không hợp lệ để gửi duyệt (phải là Active).");
        }

        if (contract.StartDate == default || contract.EndDate == default)
        {
            unmetConditions.Add("Thiếu ngày hiệu lực hợp đồng (StartDate và EndDate không được để trống).");
        }
        else if (contract.StartDate > contract.EndDate)
        {
            unmetConditions.Add("Thời gian hiệu lực không hợp lệ: ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
        }

        if (contract.Value <= 0)
        {
            unmetConditions.Add("Giá trị hợp đồng phải lớn hơn 0.");
        }

        if (string.IsNullOrWhiteSpace(contract.ServiceTerms))
        {
            unmetConditions.Add("Thiếu nội dung điều khoản dịch vụ bắt buộc (ServiceTerms).");
        }

        if (string.IsNullOrWhiteSpace(contract.PaymentTerms))
        {
            unmetConditions.Add("Thiếu nội dung điều khoản thanh toán bắt buộc (PaymentTerms).");
        }

        if (string.IsNullOrWhiteSpace(contract.AttachmentUrl))
        {
            unmetConditions.Add("Thiếu tệp đính kèm bắt buộc (AttachmentUrl).");
        }

        return unmetConditions;
    }
}
