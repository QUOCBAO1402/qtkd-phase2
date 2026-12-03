using QTKD.Api.Models;

namespace QTKD.Api.Services;

public static class ContractBusinessRules
{
    private static readonly HashSet<string> AllowedSubmitRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "SalesStaff",
        "Admin"
    };

    /// <summary>
    /// AC01: Kiểm tra quyền gửi hợp đồng trình duyệt (mô phỏng qua vai trò).
    /// </summary>
    public static bool CanSubmitRole(string? role)
    {
        string normalized = string.IsNullOrWhiteSpace(role) ? "SalesStaff" : role.Trim();
        return AllowedSubmitRoles.Contains(normalized);
    }

    /// <summary>
    /// CTR-01: Chỉ cho phép chỉnh sửa hợp đồng ở trạng thái Draft hoặc RevisionRequested.
    /// </summary>
    public static bool CanEdit(string status)
    {
        return string.Equals(status, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, ContractStatuses.RevisionRequested, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// AC02: Hợp đồng chỉ được phép gửi trình duyệt khi đang ở trạng thái Draft.
    /// </summary>
    public static bool CanSubmitState(string status)
    {
        return string.Equals(status, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// CTR-03: Không được chuyển trực tiếp từ Draft sang Approved.
    /// </summary>
    public static bool IsDirectDraftToApproved(string currentStatus, string targetStatus)
    {
        return string.Equals(currentStatus, ContractStatuses.Draft, StringComparison.OrdinalIgnoreCase)
            && string.Equals(targetStatus, ContractStatuses.Approved, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// CTR-02: Kiểm tra đầy đủ điều kiện để gửi hợp đồng trình duyệt.
    /// Trả về danh sách các điều kiện chưa đạt (rỗng nghĩa là hợp lệ).
    /// </summary>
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

        if (contract.StartDate > contract.EndDate)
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
