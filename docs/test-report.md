# Báo cáo Kiểm thử & Minh chứng — Tuần 07 (QTKD)

## 1. Tổng quan kết quả chạy kiểm thử tự động

- **Lệnh thực thi:**
  ```powershell
  dotnet test QTKD.sln --logger "trx;LogFileName=th7-test-results.trx" --results-directory "docs/test-results"
  ```
- **Kết quả:** **37 / 37 Passed** (`Failed: 0`, `Skipped: 0`, `Duration: ~2s`).
- **File minh chứng TRX:** [docs/test-results/th7-test-results.trx](test-results/th7-test-results.trx)
- **Kiến trúc bộ kiểm thử (`tests/QTKD.Tests`):**
  - **Unit Tests** (`tests/QTKD.Tests/UnitTests/ContractBusinessRulesTests.cs`): kiểm thử trực tiếp logic nghiệp vụ `CTR-01`, `CTR-02`, `CTR-03`, `AC01`, `AC02` (không phụ thuộc HTTP/DB).
  - **Integration Tests** (`tests/QTKD.Tests/IntegrationTests/QtkdApiIntegrationTests.cs` + `QtkdWebApplicationFactory.cs`): khởi chạy Web API trong bộ nhớ qua `WebApplicationFactory<Program>` ở môi trường `Testing` và dùng **database kiểm thử SQLite in-memory riêng biệt** (có bật `PRAGMA foreign_keys = ON`), tách hoàn toàn khỏi database PostgreSQL `qtkd_db`. Mỗi test kiểm tra đủ **HTTP status**, **nội dung JSON trả về** và **dữ liệu thực tế trong DB**.

---

## 2. Bảng tổng hợp 8 Test Case tối thiểu (`TC01–TC08`)

| Mã TC | Dữ liệu / Thao tác | Kết quả mong đợi | Loại test | Tên hàm kiểm thử | Kết quả |
| --- | --- | --- | --- | --- | --- |
| **TC01** | Tạo Customer hợp lệ (`POST /api/customers`) | `201 Created`, trả JSON đúng và đọc lại được từ DB | Tự động (Integration) | `TC01_CreateValidCustomer_ShouldReturn201AndPersistInDatabase` | **Pass** |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc | `400 Bad Request`, có `CUSTOMER_VALIDATION_ERROR` & danh sách lỗi; DB có 0 dòng | Tự động (Integration) | `TC02_CreateCustomerMissingRequiredFields_ShouldReturn400AndNotPersist` | **Pass** |
| **TC03** | Sửa Contract ở trạng thái `Draft` (`PUT /api/contracts/{id}`) | `200 OK`, dữ liệu `Value` và `AttachmentUrl` cập nhật đúng trong DB | Tự động (Integration) | `TC03_UpdateContractInDraft_ShouldReturn200AndPersistChanges` | **Pass** |
| **TC04** | Sửa Contract ở trạng thái `PendingApproval` (`CTR-01`) | `409 Conflict` (`CTR_01_INVALID_STATUS`); `Value` và `Status` trong DB giữ nguyên | Tự động (Integration) | `TC04_UpdateContractInPendingApproval_ShouldReturn409AndKeepDataUnchanged` | **Pass** |
| **TC05** | Submit Contract thiếu điều kiện `CTR-02` (thiếu `AttachmentUrl`) | `400 Bad Request` (`CTR_02_UNMET`); DB vẫn là `Draft`, `0` bản ghi `ContractSubmissions` | Tự động (Integration) | `TC05_SubmitContractMissingCtr02_ShouldReturn400AndRemainDraft` | **Pass** |
| **TC06** | Submit Contract hợp lệ (`POST /api/contracts/{id}/submit`) | `200 OK`, có `ApprovalId`; DB chuyển sang `PendingApproval` và có đúng `1` bản ghi `ContractSubmissions` | Tự động (Integration) | `TC06_SubmitValidContract_ShouldReturn200AndMoveToPendingApprovalInDatabase` | **Pass** |
| **TC07** | Thử chuyển `Draft` thẳng `Approved` (`CTR-03` qua `POST` & `PUT`) | `409 Conflict` (`CTR_03_DIRECT_APPROVAL_FORBIDDEN`); DB vẫn giữ nguyên `Draft` | Tự động (Integration) | `TC07_DirectDraftToApproved_ShouldReturn409AndRemainDraftInDatabase` | **Pass** |
| **TC08** | Submit lặp một Contract (cùng `Idempotency-Key` & không có key) | Cùng key trả lại `ApprovalId` cũ (`isDuplicate: true`); không key trả `409`; DB vẫn chỉ có đúng `1` bản ghi `ContractSubmissions` | Tự động (Integration) | `TC08_SubmitSameContractRepeatedly_ShouldNotCreateDuplicateSubmission` | **Pass** |

> Cả **8/8 test case bắt buộc (`TC01–TC08`)** đều đã được **tự động hóa 100%** (không có test case nào phải chạy thủ công). Ngoài ra còn bổ sung tự động hóa cho `AC01` (role không có quyền trả `403`), `Pricing` (`PriceList` & `PriceItem`) và regression test cho lỗi ngày hiệu lực mặc định.

---

## 3. Tóm tắt Unit Test cho `CTR-01`, `CTR-02`, `CTR-03`

| Quy tắc | Trường hợp đúng (Pass) | Trường hợp sai (Reject) | Kết quả |
| --- | --- | --- | --- |
| **CTR-01** | `CanEdit("Draft")`, `CanEdit("RevisionRequested")` → `true` | `CanEdit` với `PendingApproval`, `Approved`, `Rejected`, `Active`, `Expired`, `Cancelled` → `false` | **Pass** |
| **CTR-02** | `ValidateCtr02ForSubmit` với hợp đồng đủ Customer `Active`, ngày hợp lệ, `Value > 0`, `ServiceTerms`, `PaymentTerms`, `AttachmentUrl` → danh sách lỗi rỗng | Thiếu `AttachmentUrl`; Customer `Inactive`; `StartDate > EndDate`; `StartDate`/`EndDate` bỏ trống (`0001-01-01`); thiếu nội dung & `Value <= 0` → trả danh sách lỗi tương ứng | **Pass** |
| **CTR-03** | `IsDirectDraftToApproved("Draft", "PendingApproval")` và `("PendingApproval", "Approved")` → `false` | `IsDirectDraftToApproved("Draft", "Approved")` → `true` | **Pass** |
| **AC01 & AC02** | `CanSubmitRole` với `SalesStaff`, `Admin`, `null`; `CanSubmitState("Draft")` → `true` | `CanSubmitRole` với `Viewer`, `Guest`; `CanSubmitState` với `PendingApproval`, `Approved`, `RevisionRequested` → `false` | **Pass** |

---

## 4. Lỗi đã phát hiện & khắc phục trong quá trình kiểm thử

### Lỗi #1: Bỏ trống ngày hiệu lực (`StartDate` / `EndDate`) không bị chặn khi tạo hợp đồng và kiểm tra `CTR-02`
- **Cách tái hiện:**
  1. Gửi `POST /api/contracts` thiếu trường `startDate` và `endDate` (hoặc truyền `DateOnly` mặc định `0001-01-01`).
  2. Hoặc gọi `ContractBusinessRules.ValidateCtr02ForSubmit` với `StartDate = default` và `EndDate = default`.
  3. Trước khi sửa, hệ thống không báo lỗi `400` và cho phép lưu hợp đồng có ngày hiệu lực `0001-01-01` (2 test `Ctr02_ValidateForSubmit_ShouldReturnError_WhenEffectiveDatesAreDefault` và `CreateContractWithDefaultDates_ShouldReturn400AndNotPersist` thất bại ở lần chạy đầu: `35/37 Passed, 2 Failed`).
- **Nguyên nhân:** Kiểu `DateOnly` trong C# khi bị bỏ trống trong JSON sẽ nhận giá trị mặc định `DateOnly.MinValue` (`0001-01-01`). Điều kiện kiểm tra cũ chỉ so sánh `startDate > endDate`, nên `0001-01-01 > 0001-01-01` cho kết quả `false` và lọt qua bước kiểm tra.
- **Cách sửa:** Bổ sung kiểm tra `startDate == default || endDate == default` trước khi so sánh `startDate > endDate` trong cả `ContractService.ValidateBaseFields` và `ContractBusinessRules.ValidateCtr02ForSubmit`.
- **Commit sửa lỗi:** `2482154` — `fix(th7): reject default/missing effective dates (0001-01-01) in contract validation and CTR-02`.
- **Kiểm chứng sau sửa:** Chạy lại `dotnet test` → **37/37 Passed (0 Failed)**.

---

## 5. Giới hạn còn tồn tại theo phạm vi Phase 2
- Phân quyền gửi duyệt (`AC01`) hiện vẫn mô phỏng qua header `X-User-Role` (chưa tích hợp JWT/Identity thật).
- Luồng Approval nhiều cấp (Approve / Reject / Request Revision) và ký điện tử nằm ngoài phạm vi bắt buộc của Phase 2.
- Gói kiểm thử `Microsoft.EntityFrameworkCore.Sqlite 10.0.3` hiện có cảnh báo phụ thuộc `NU1903` ở gói `SQLitePCLRaw.lib.e_sqlite3` (chỉ dùng trong project test nội bộ, không nằm trong `QTKD.Api` chạy thực tế với PostgreSQL).
