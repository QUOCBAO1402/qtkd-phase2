using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QTKD.Api.Data;
using QTKD.Api.DTOs;
using QTKD.Api.Models;

namespace QTKD.Tests.IntegrationTests;

public class QtkdApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class ApiErrorResponse
    {
        public int StatusCode { get; set; }
        public string ErrorCode { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = new();
    }

    // TC01: Tao Customer hop le -> 201 Created, tra JSON dung va doc lai duoc tu DB
    [Fact]
    public async Task TC01_CreateValidCustomer_ShouldReturn201AndPersistInDatabase()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerRequest request = new()
        {
            CustomerCode = "KH-TC01",
            Name = "Công ty Minh Phát",
            TaxCode = "0312456789",
            Address = "120 Nguyễn Văn Linh, Quận 7, TP.HCM",
            Representative = "Nguyễn Minh Phát",
            ContactInfo = "0909123456",
            Status = CustomerStatuses.Active
        };

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/customers", request);
        CustomerResponse? created = await response.Content.ReadFromJsonAsync<CustomerResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(created);
        Assert.True(created!.Id > 0);
        Assert.Equal("KH-TC01", created.CustomerCode);
        Assert.Equal("Công ty Minh Phát", created.Name);

        // Kiem tra doc lai qua API va truc tiep trong DB kiem thu
        HttpResponseMessage getResponse = await client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Customer? fromDb = await db.Customers.FindAsync(created.Id);
        Assert.NotNull(fromDb);
        Assert.Equal("KH-TC01", fromDb!.CustomerCode);
        Assert.Equal(CustomerStatuses.Active, fromDb.Status);
    }

    // TC02: Tao Customer thieu thong tin bat buoc -> 400 Bad Request, co thong bao loi va khong luu vao DB
    [Fact]
    public async Task TC02_CreateCustomerMissingRequiredFields_ShouldReturn400AndNotPersist()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerRequest invalidRequest = new()
        {
            CustomerCode = "",
            Name = "   ",
            TaxCode = "",
            Status = CustomerStatuses.Active
        };

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/customers", invalidRequest);
        ApiErrorResponse? error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(error);
        Assert.Equal("CUSTOMER_VALIDATION_ERROR", error!.ErrorCode);
        Assert.True(error.Errors.Count >= 3);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Assert.Equal(0, await db.Customers.CountAsync());
    }

    // TC03: Sua Contract o trang thai Draft -> 200 OK va cap nhat dung trong DB
    [Fact]
    public async Task TC03_UpdateContractInDraft_ShouldReturn200AndPersistChanges()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC03");
        ContractResponse draft = await CreateContractAsync(client, "HD-2026-TC03", customer.Id, attachmentUrl: null);

        UpdateContractRequest updateRequest = new()
        {
            ContractNo = "HD-2026-TC03",
            CustomerId = customer.Id,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 500_000_000m,
            PaymentTerms = "Thanh toán trong 15 ngày.",
            ServiceTerms = "Dịch vụ bốc xếp và lưu kho.",
            AttachmentUrl = "https://docs.abc-port.vn/contracts/hd-tc03.pdf"
        };

        HttpResponseMessage response = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", updateRequest);
        ContractResponse? updated = await response.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(500_000_000m, updated!.Value);
        Assert.Equal("https://docs.abc-port.vn/contracts/hd-tc03.pdf", updated.AttachmentUrl);
        Assert.Equal(ContractStatuses.Draft, updated.Status);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(draft.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(500_000_000m, fromDb!.Value);
        Assert.Equal("https://docs.abc-port.vn/contracts/hd-tc03.pdf", fromDb.AttachmentUrl);
    }

    // TC04: Sua Contract o trang thai PendingApproval -> 409 Conflict (CTR-01) va giu nguyen du lieu DB
    [Fact]
    public async Task TC04_UpdateContractInPendingApproval_ShouldReturn409AndKeepDataUnchanged()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC04");
        ContractResponse contract = await CreateContractAsync(
            client,
            "HD-2026-TC04",
            customer.Id,
            attachmentUrl: "https://docs.abc-port.vn/contracts/hd-tc04.pdf");

        HttpResponseMessage submitResp = await SendSubmitAsync(client, contract.Id, "key-tc04", "SalesStaff");
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        UpdateContractRequest editAttempt = new()
        {
            ContractNo = "HD-2026-TC04",
            CustomerId = customer.Id,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 999_000_000m,
            PaymentTerms = "Sửa trái phép",
            ServiceTerms = "Sửa trái phép",
            AttachmentUrl = "https://docs.abc-port.vn/contracts/hd-tc04.pdf"
        };

        HttpResponseMessage updateResp = await client.PutAsJsonAsync($"/api/contracts/{contract.Id}", editAttempt);
        ApiErrorResponse? error = await updateResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, updateResp.StatusCode);
        Assert.NotNull(error);
        Assert.Equal("CTR_01_INVALID_STATUS", error!.ErrorCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(contract.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(ContractStatuses.PendingApproval, fromDb!.Status);
        Assert.Equal(450_000_000m, fromDb.Value);
    }

    // TC05: Submit Contract thieu dieu kien CTR-02 -> 400 Bad Request, DB van la Draft, 0 submission
    [Fact]
    public async Task TC05_SubmitContractMissingCtr02_ShouldReturn400AndRemainDraft()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC05");
        ContractResponse draft = await CreateContractAsync(client, "HD-2026-TC05", customer.Id, attachmentUrl: null);

        HttpResponseMessage submitResp = await SendSubmitAsync(client, draft.Id, "key-tc05", "SalesStaff");
        ApiErrorResponse? error = await submitResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, submitResp.StatusCode);
        Assert.NotNull(error);
        Assert.Equal("CTR_02_UNMET", error!.ErrorCode);
        Assert.Contains(error.Errors, e => e.Contains("AttachmentUrl", StringComparison.OrdinalIgnoreCase));

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(draft.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(ContractStatuses.Draft, fromDb!.Status);
        Assert.Null(fromDb.SubmittedAt);
        Assert.Equal(0, await db.ContractSubmissions.CountAsync(s => s.ContractId == draft.Id));
    }

    // TC06: Submit Contract hop le -> 200 OK, chuyen sang PendingApproval va luu 1 ban ghi ContractSubmissions
    [Fact]
    public async Task TC06_SubmitValidContract_ShouldReturn200AndMoveToPendingApprovalInDatabase()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC06");
        ContractResponse draft = await CreateContractAsync(
            client,
            "HD-2026-TC06",
            customer.Id,
            attachmentUrl: "https://docs.abc-port.vn/contracts/hd-tc06.pdf");

        HttpResponseMessage submitResp = await SendSubmitAsync(client, draft.Id, "key-tc06", "SalesStaff");
        SubmitContractResponse? result = await submitResp.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);
        Assert.NotNull(result);
        Assert.Equal(ContractStatuses.PendingApproval, result!.Status);
        Assert.False(string.IsNullOrWhiteSpace(result.ApprovalId));
        Assert.False(result.IsDuplicate);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(draft.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(ContractStatuses.PendingApproval, fromDb!.Status);
        Assert.NotNull(fromDb.SubmittedAt);

        List<ContractSubmission> submissions = await db.ContractSubmissions
            .Where(s => s.ContractId == draft.Id)
            .ToListAsync();
        Assert.Single(submissions);
        Assert.Equal(result.ApprovalId, submissions[0].ApprovalId);
    }

    // TC07: Thu chuyen Draft thang Approved (CTR-03) -> 409 Conflict va DB van la Draft
    [Fact]
    public async Task TC07_DirectDraftToApproved_ShouldReturn409AndRemainDraftInDatabase()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC07");

        // Truong hop 7a: Tao moi nhung truyen thang status = Approved
        CreateContractRequest createApproved = new()
        {
            ContractNo = "HD-2026-TC07-BAD",
            CustomerId = customer.Id,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 200_000_000m,
            Status = ContractStatuses.Approved
        };
        HttpResponseMessage createResp = await client.PostAsJsonAsync("/api/contracts", createApproved);
        ApiErrorResponse? createErr = await createResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, createResp.StatusCode);
        Assert.Equal("CTR_03_DIRECT_APPROVAL_FORBIDDEN", createErr!.ErrorCode);

        // Truong hop 7b: Hop dong dang Draft, thu PUT doi thang sang Approved
        ContractResponse draft = await CreateContractAsync(
            client,
            "HD-2026-TC07",
            customer.Id,
            attachmentUrl: "https://docs.abc-port.vn/contracts/hd-tc07.pdf");

        UpdateContractRequest putApproved = new()
        {
            ContractNo = "HD-2026-TC07",
            CustomerId = customer.Id,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 450_000_000m,
            PaymentTerms = "Thanh toán trong 15 ngày.",
            ServiceTerms = "Dịch vụ bốc xếp.",
            AttachmentUrl = "https://docs.abc-port.vn/contracts/hd-tc07.pdf",
            Status = ContractStatuses.Approved
        };

        HttpResponseMessage putResp = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", putApproved);
        ApiErrorResponse? putErr = await putResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, putResp.StatusCode);
        Assert.Equal("CTR_03_DIRECT_APPROVAL_FORBIDDEN", putErr!.ErrorCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(draft.Id);
        Assert.NotNull(fromDb);
        Assert.Equal(ContractStatuses.Draft, fromDb!.Status);
    }

    // TC08: Submit lap mot Contract -> khong tao them ban ghi xu ly trung trong DB
    [Fact]
    public async Task TC08_SubmitSameContractRepeatedly_ShouldNotCreateDuplicateSubmission()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-TC08");
        ContractResponse draft = await CreateContractAsync(
            client,
            "HD-2026-TC08",
            customer.Id,
            attachmentUrl: "https://docs.abc-port.vn/contracts/hd-tc08.pdf");

        // Lan 1: Gui hop le voi Idempotency-Key
        HttpResponseMessage firstResp = await SendSubmitAsync(client, draft.Id, "idem-tc08", "SalesStaff");
        SubmitContractResponse? firstBody = await firstResp.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.OK, firstResp.StatusCode);
        Assert.False(firstBody!.IsDuplicate);

        // Lan 2: Gui lap cung Idempotency-Key -> tra ket qua cu, isDuplicate = true
        HttpResponseMessage secondResp = await SendSubmitAsync(client, draft.Id, "idem-tc08", "SalesStaff");
        SubmitContractResponse? secondBody = await secondResp.Content.ReadFromJsonAsync<SubmitContractResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.OK, secondResp.StatusCode);
        Assert.True(secondBody!.IsDuplicate);
        Assert.Equal(firstBody.ApprovalId, secondBody.ApprovalId);

        // Lan 3: Gui lap khong dung key cu -> 409 Conflict
        HttpResponseMessage thirdResp = await SendSubmitAsync(client, draft.Id, null, "SalesStaff");
        ApiErrorResponse? thirdErr = await thirdResp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, thirdResp.StatusCode);
        Assert.Equal("CONTRACT_ALREADY_SUBMITTED", thirdErr!.ErrorCode);

        // Kiem tra DB: chi co duy nhat 1 ban ghi ContractSubmissions
        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        int submissionCount = await db.ContractSubmissions.CountAsync(s => s.ContractId == draft.Id);
        Assert.Equal(1, submissionCount);
    }

    // AC01: Nguoi dung khong co quyen gui duyet -> 403 Forbidden va khong doi trang thai
    [Fact]
    public async Task Ac01_SubmitWithUnauthorizedRole_ShouldReturn403AndKeepDraft()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-AC01");
        ContractResponse draft = await CreateContractAsync(
            client,
            "HD-2026-AC01",
            customer.Id,
            attachmentUrl: "https://docs.abc-port.vn/contracts/hd-ac01.pdf");

        HttpResponseMessage resp = await SendSubmitAsync(client, draft.Id, "key-ac01", "Viewer");
        ApiErrorResponse? error = await resp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        Assert.Equal("UNAUTHORIZED_SUBMIT", error!.ErrorCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Contract? fromDb = await db.Contracts.FindAsync(draft.Id);
        Assert.Equal(ContractStatuses.Draft, fromDb!.Status);
        Assert.Equal(0, await db.ContractSubmissions.CountAsync(s => s.ContractId == draft.Id));
    }

    // Bug regression test: Tao Contract thieu ngay hieu luc (default 0001-01-01) phai bi tu choi 400
    [Fact]
    public async Task CreateContractWithDefaultDates_ShouldReturn400AndNotPersist()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-DATE");

        CreateContractRequest missingDatesRequest = new()
        {
            ContractNo = "HD-2026-NODATE",
            CustomerId = customer.Id,
            StartDate = default,
            EndDate = default,
            Value = 100_000_000m
        };

        HttpResponseMessage resp = await client.PostAsJsonAsync("/api/contracts", missingDatesRequest);
        ApiErrorResponse? error = await resp.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.NotNull(error);
        Assert.Equal("CONTRACT_VALIDATION_ERROR", error!.ErrorCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        Assert.Equal(0, await db.Contracts.CountAsync());
    }

    // Pricing: Kiem tra tao PriceList va them PriceItem (don gia 0 -> 400, hop le -> 201, trung ma -> 409)
    [Fact]
    public async Task Pricing_CreatePriceListAndItems_ShouldValidateAndPersistInDatabase()
    {
        using QtkdWebApplicationFactory factory = new();
        using HttpClient client = factory.CreateClient();

        CustomerResponse customer = await CreateCustomerAsync(client, "KH-PRC");

        CreatePriceListRequest priceListReq = new()
        {
            Name = "Bảng giá kiểm thử 2026",
            CustomerId = customer.Id,
            EffectiveDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Status = PriceListStatuses.Effective
        };

        HttpResponseMessage plResp = await client.PostAsJsonAsync("/api/pricelists", priceListReq);
        PriceListResponse? pl = await plResp.Content.ReadFromJsonAsync<PriceListResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.Created, plResp.StatusCode);
        Assert.NotNull(pl);

        // Don gia <= 0 bi tu choi 400
        CreatePriceItemRequest badItem = new()
        {
            ServiceCode = "BX-20",
            ServiceName = "Bốc xếp 20ft",
            Unit = "Container",
            UnitPrice = 0
        };
        HttpResponseMessage badItemResp = await client.PostAsJsonAsync($"/api/pricelists/{pl!.Id}/items", badItem);
        Assert.Equal(HttpStatusCode.BadRequest, badItemResp.StatusCode);

        // Don gia hop le thanh cong 201
        CreatePriceItemRequest validItem = new()
        {
            ServiceCode = "BX-20",
            ServiceName = "Bốc xếp 20ft",
            Unit = "Container",
            UnitPrice = 1_250_000m
        };
        HttpResponseMessage okItemResp = await client.PostAsJsonAsync($"/api/pricelists/{pl.Id}/items", validItem);
        Assert.Equal(HttpStatusCode.Created, okItemResp.StatusCode);

        // Trung ServiceCode trong cung bang gia -> 409
        HttpResponseMessage dupItemResp = await client.PostAsJsonAsync($"/api/pricelists/{pl.Id}/items", validItem);
        Assert.Equal(HttpStatusCode.Conflict, dupItemResp.StatusCode);

        using IServiceScope scope = factory.Services.CreateScope();
        QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        List<PriceItem> items = await db.PriceItems.Where(i => i.PriceListId == pl.Id).ToListAsync();
        Assert.Single(items);
        Assert.Equal(1_250_000m, items[0].UnitPrice);
    }

    private static async Task<CustomerResponse> CreateCustomerAsync(HttpClient client, string code)
    {
        CustomerRequest req = new()
        {
            CustomerCode = code,
            Name = $"Khách hàng {code}",
            TaxCode = "0312456789",
            Address = "TP.HCM",
            Representative = "Nguyễn Văn A",
            ContactInfo = "0909123456",
            Status = CustomerStatuses.Active
        };

        HttpResponseMessage resp = await client.PostAsJsonAsync("/api/customers", req);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<CustomerResponse>(JsonOptions))!;
    }

    private static async Task<ContractResponse> CreateContractAsync(
        HttpClient client,
        string contractNo,
        int customerId,
        string? attachmentUrl)
    {
        CreateContractRequest req = new()
        {
            ContractNo = contractNo,
            CustomerId = customerId,
            StartDate = new DateOnly(2026, 12, 1),
            EndDate = new DateOnly(2027, 11, 30),
            Value = 450_000_000m,
            PaymentTerms = "Thanh toán chuyển khoản trong 15 ngày.",
            ServiceTerms = "Dịch vụ bốc xếp container và lưu kho tại cảng ABC.",
            AttachmentUrl = attachmentUrl
        };

        HttpResponseMessage resp = await client.PostAsJsonAsync("/api/contracts", req);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<ContractResponse>(JsonOptions))!;
    }

    private static Task<HttpResponseMessage> SendSubmitAsync(
        HttpClient client,
        int contractId,
        string? idempotencyKey,
        string? userRole)
    {
        HttpRequestMessage msg = new(HttpMethod.Post, $"/api/contracts/{contractId}/submit")
        {
            Content = JsonContent.Create(new SubmitContractRequest
            {
                Comment = "Trình duyệt hợp đồng trong integration test."
            })
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            msg.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        if (!string.IsNullOrWhiteSpace(userRole))
        {
            msg.Headers.Add("X-User-Role", userRole);
        }

        return client.SendAsync(msg);
    }
}
