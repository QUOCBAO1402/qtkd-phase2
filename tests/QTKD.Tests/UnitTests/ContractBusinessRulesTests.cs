using QTKD.Api.Models;
using QTKD.Api.Services;

namespace QTKD.Tests.UnitTests;

public class ContractBusinessRulesTests
{
    // CTR-01: Truong hop dung - cho sua o Draft va RevisionRequested
    [Theory]
    [InlineData(ContractStatuses.Draft)]
    [InlineData(ContractStatuses.RevisionRequested)]
    public void Ctr01_CanEdit_ShouldReturnTrue_ForDraftOrRevisionRequested(string status)
    {
        bool canEdit = ContractBusinessRules.CanEdit(status);

        Assert.True(canEdit);
    }

    // CTR-01: Truong hop sai - khong cho sua o PendingApproval va cac trang thai khac
    [Theory]
    [InlineData(ContractStatuses.PendingApproval)]
    [InlineData(ContractStatuses.Approved)]
    [InlineData(ContractStatuses.Rejected)]
    [InlineData(ContractStatuses.Active)]
    [InlineData(ContractStatuses.Expired)]
    [InlineData(ContractStatuses.Cancelled)]
    public void Ctr01_CanEdit_ShouldReturnFalse_ForNonEditableStatuses(string status)
    {
        bool canEdit = ContractBusinessRules.CanEdit(status);

        Assert.False(canEdit);
    }

    // CTR-02: Truong hop dung - du khach hang Active, ngay hieu luc, gia tri, noi dung va tep
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnEmpty_WhenAllRequirementsMet()
    {
        Contract contract = BuildValidDraftContract();

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.Empty(errors);
    }

    // CTR-02: Truong hop sai - thieu tep dinh kem bat buoc
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnError_WhenAttachmentMissing()
    {
        Contract contract = BuildValidDraftContract();
        contract.AttachmentUrl = null;

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("AttachmentUrl", StringComparison.OrdinalIgnoreCase));
    }

    // CTR-02: Truong hop sai - khach hang dang Inactive
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnError_WhenCustomerInactive()
    {
        Contract contract = BuildValidDraftContract();
        contract.Customer!.Status = CustomerStatuses.Inactive;

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("Active", StringComparison.OrdinalIgnoreCase));
    }

    // CTR-02: Truong hop sai - ngay bat dau lon hon ngay ket thuc
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnError_WhenStartDateAfterEndDate()
    {
        Contract contract = BuildValidDraftContract();
        contract.StartDate = new DateOnly(2027, 12, 1);
        contract.EndDate = new DateOnly(2026, 12, 1);

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("hiệu lực", StringComparison.OrdinalIgnoreCase));
    }

    // CTR-02: Truong hop sai - ngay hieu luc bi bo trong (gia tri mac dinh 0001-01-01)
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnError_WhenEffectiveDatesAreDefault()
    {
        Contract contract = BuildValidDraftContract();
        contract.StartDate = default;
        contract.EndDate = default;

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("ngày hiệu lực", StringComparison.OrdinalIgnoreCase));
    }

    // CTR-02: Truong hop sai - thieu dieu khoan dich vu, thanh toan va gia tri <= 0
    [Fact]
    public void Ctr02_ValidateForSubmit_ShouldReturnMultipleErrors_WhenContentAndValueInvalid()
    {
        Contract contract = BuildValidDraftContract();
        contract.Value = 0;
        contract.ServiceTerms = "   ";
        contract.PaymentTerms = null;

        List<string> errors = ContractBusinessRules.ValidateCtr02ForSubmit(contract);

        Assert.True(errors.Count >= 3);
    }

    // CTR-03: Truong hop sai - chuyen truc tiep Draft sang Approved phai bi phat hien
    [Fact]
    public void Ctr03_IsDirectDraftToApproved_ShouldReturnTrue_WhenDraftToApproved()
    {
        bool isForbidden = ContractBusinessRules.IsDirectDraftToApproved(
            ContractStatuses.Draft,
            ContractStatuses.Approved);

        Assert.True(isForbidden);
    }

    // CTR-03: Truong hop dung - Draft sang PendingApproval khong vi pham CTR-03
    [Theory]
    [InlineData(ContractStatuses.Draft, ContractStatuses.PendingApproval)]
    [InlineData(ContractStatuses.PendingApproval, ContractStatuses.Approved)]
    public void Ctr03_IsDirectDraftToApproved_ShouldReturnFalse_ForValidTransitions(string current, string target)
    {
        bool isForbidden = ContractBusinessRules.IsDirectDraftToApproved(current, target);

        Assert.False(isForbidden);
    }

    // AC01: Kiem tra quyen gui duyet theo vai tro
    [Theory]
    [InlineData("SalesStaff", true)]
    [InlineData("Admin", true)]
    [InlineData(null, true)]
    [InlineData("Viewer", false)]
    [InlineData("Guest", false)]
    public void Ac01_CanSubmitRole_ShouldMatchExpectedPermission(string? role, bool expected)
    {
        bool allowed = ContractBusinessRules.CanSubmitRole(role);

        Assert.Equal(expected, allowed);
    }

    // AC02: Kiem tra trang thai hop le de gui duyet (chi Draft)
    [Theory]
    [InlineData(ContractStatuses.Draft, true)]
    [InlineData(ContractStatuses.PendingApproval, false)]
    [InlineData(ContractStatuses.Approved, false)]
    [InlineData(ContractStatuses.RevisionRequested, false)]
    public void Ac02_CanSubmitState_ShouldAllowOnlyDraft(string status, bool expected)
    {
        bool canSubmit = ContractBusinessRules.CanSubmitState(status);

        Assert.Equal(expected, canSubmit);
    }

    private static Contract BuildValidDraftContract()
    {
        return new Contract
        {
            Id = 1,
            ContractNo = "HD-2026-UT01",
            CustomerId = 1,
            Customer = new Customer
            {
                Id = 1,
                CustomerCode = "KH-UT01",
                Name = "Công ty Minh Phát",
                TaxCode = "0312456789",
                Status = CustomerStatuses.Active
            },
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 450_000_000m,
            PaymentTerms = "Thanh toán trong 15 ngày.",
            ServiceTerms = "Dịch vụ bốc xếp container và lưu kho.",
            AttachmentUrl = "https://docs.abc-port.vn/contracts/hd-ut01.pdf",
            Status = ContractStatuses.Draft
        };
    }
}
