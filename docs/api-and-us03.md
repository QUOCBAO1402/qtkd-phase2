# Tài liệu API, Đặc tả US03 & Đối chiếu Business Rules (Tuần 06)

## 1. Đặc tả User Story US03 — Gửi hợp đồng trình duyệt

- **User Story (US03):** *Với vai trò là Nhân viên Kinh doanh (`SalesStaff`), tôi muốn gửi một hợp đồng đã hoàn thiện để trình duyệt, để các bên có thẩm quyền có thể rà soát và phê duyệt trước khi hợp đồng có hiệu lực.*
- **Trạng thái trước / sau:** `Draft` → `PendingApproval` *(không cho phép chuyển thẳng từ `Draft` sang `Approved`)*.
- **Tiền điều kiện (Preconditions):** Hợp đồng tồn tại trong hệ thống, người gửi có quyền (`SalesStaff`), hợp đồng đang ở trạng thái `Draft`.

### Acceptance Criteria (`AC01–AC05`)
| Mã AC | Yêu cầu | Kết quả API mong đợi |
| --- | --- | --- |
| **AC01** | Người dùng không có quyền gửi duyệt → từ chối, không làm thay đổi hợp đồng | `403 Forbidden` (`UNAUTHORIZED_SUBMIT`) |
| **AC02** | Hợp đồng không ở trạng thái được gửi (`Draft`) → từ chối | `409 Conflict` (`CONTRACT_INVALID_STATE` / `CONTRACT_ALREADY_SUBMITTED`) |
| **AC03** | Chưa đạt điều kiện `CTR-02` → không tạo bản ghi phê duyệt, giữ nguyên `Draft`, trả danh sách điều kiện chưa đạt | `400 Bad Request` (`CTR_02_UNMET`) kèm mảng `errors` |
| **AC04** | Đạt đủ mọi điều kiện → tạo bản ghi yêu cầu phê duyệt (`approvalId`), cập nhật trạng thái sang `PendingApproval`, ghi lịch sử | `200 OK` gồm `contractId`, `status: "PendingApproval"`, `approvalId`, `submittedAt` |
| **AC05** | Gửi lặp / đồng thời cùng một hợp đồng → không được tạo thêm bản ghi phê duyệt trùng lặp | Cùng `Idempotency-Key` trả lại kết quả cũ (`200 OK`, `isDuplicate: true`, không thêm dòng mới); gửi lặp không cùng key trả `409 Conflict` |

---

## 2. Cách mô phỏng, Giả định (`CTR-02`) & Giới hạn phiên bản hiện tại

### Cách mô phỏng gửi trình duyệt
- Vì Tuần 06 chưa yêu cầu xây dựng đầy đủ module Approval nhiều cấp, hệ thống mô phỏng bước khởi tạo luồng phê duyệt bằng bảng **`ContractSubmissions`** (bổ sung qua migration `AddContractSubmissions`).
- Khi `POST /api/contracts/{id}/submit` hợp lệ:
  1. Hệ thống đổi `Contracts.Status` từ `Draft` → `PendingApproval` và lưu `SubmittedAt`.
  2. Hệ thống tạo 1 bản ghi trong `ContractSubmissions` kèm mã `ApprovalId` (`APR-yyyyMMdd-XXXXXX`), `IdempotencyKey`, `Comment`, `SubmittedBy`, `FromStatus`, `ToStatus`, `SubmittedAt`.
  3. Có thể gọi `GET /api/contracts/{id}/submissions` hoặc truy vấn bảng `"ContractSubmissions"` trong PostgreSQL để xác nhận **chỉ có đúng 1 bản ghi** được tạo kể cả khi bấm gửi nhiều lần.

### Giả định cho bản demo & các điểm cần xác nhận (`Needs Confirmation`)
- **Giả định `CTR-02` (nội dung & tệp bắt buộc):** Trong bản demo hiện tại, một hợp đồng hợp lệ để submit phải đồng thời thỏa mãn:
  1. `Customer` tồn tại và có `Status = "Active"`.
  2. `StartDate <= EndDate`.
  3. `Value > 0`.
  4. `ServiceTerms` (điều khoản dịch vụ) không rỗng.
  5. `PaymentTerms` (điều khoản thanh toán) không rỗng.
  6. `AttachmentUrl` (đường dẫn/tên tệp đính kèm) không rỗng.
- **Giả định phân quyền (`AC01`):** Mô phỏng qua HTTP header tùy chọn `X-User-Role` (mặc định là `SalesStaff` để thuận tiện kiểm thử trên Swagger; truyền giá trị khác như `Viewer` hoặc `Guest` sẽ bị từ chối `403 Forbidden`).
- **Phần cần xác nhận lại với nghiệp vụ (`Needs Confirmation` — không tự coi là yêu cầu chính thức):**
  1. Danh sách chính xác các loại tệp đính kèm và trường nội dung bắt buộc theo từng loại hợp đồng dịch vụ cảng/logistics.
  2. Sau khi gửi duyệt, cần hiển thị đích danh người duyệt kế tiếp (`next assignee`) hay chỉ hiển thị tên bước duyệt (`PendingApproval`).
- **Giới hạn phiên bản hiện tại:** Chưa có hệ thống xác thực JWT/Identity thật, chưa xây dựng các bước Approve/Reject/Request Revision của Pháp chế & Ban Giám đốc, chưa có ký điện tử và thông báo bất đồng bộ.

---

## 3. Mẫu phản hồi chuẩn hóa (Success & Error)

- **Thành công:** trả về JSON đối tượng DTO tương ứng với status `200 OK` (đọc / cập nhật / submit) hoặc `201 Created` (tạo mới).
- **Lỗi nghiệp vụ / dữ liệu (xử lý tập trung bởi `ApiExceptionMiddleware`):**

```json
{
  "statusCode": 400,
  "errorCode": "CTR_02_UNMET",
  "message": "Hợp đồng chưa đủ điều kiện gửi trình duyệt theo quy tắc CTR-02. Trạng thái hợp đồng vẫn giữ nguyên là Draft.",
  "errors": [
    "Thiếu tệp đính kèm bắt buộc (AttachmentUrl)."
  ]
}
```

| HTTP Status | Ý nghĩa | `errorCode` tiêu biểu |
| --- | --- | --- |
| `400 Bad Request` | Dữ liệu đầu vào thiếu/sai hoặc chưa đủ điều kiện `CTR-02` | `CUSTOMER_VALIDATION_ERROR`, `CONTRACT_VALIDATION_ERROR`, `CTR_02_UNMET`, `INVALID_CUSTOMER`, `INACTIVE_CUSTOMER`, `PRICELIST_VALIDATION_ERROR`, `PRICEITEM_VALIDATION_ERROR` |
| `403 Forbidden` | Người dùng không có quyền gửi duyệt (`AC01`) | `UNAUTHORIZED_SUBMIT` |
| `404 Not Found` | Không tìm thấy bản ghi theo `id` | `NOT_FOUND` |
| `409 Conflict` | Vi phạm quy tắc trạng thái (`CTR-01`, `CTR-03`, `AC02`, `AC05`) hoặc trùng mã | `CTR_01_INVALID_STATUS`, `CTR_03_DIRECT_APPROVAL_FORBIDDEN`, `CONTRACT_ALREADY_SUBMITTED`, `CONTRACT_INVALID_STATE`, `DUPLICATE_CUSTOMER_CODE`, `DUPLICATE_CONTRACT_NO`, `DUPLICATE_SERVICE_CODE` |

---

## 4. Danh sách API & Request/Response mẫu

### 4.1. Customer (`/api/customers`)
- `GET /api/customers` — Lấy danh sách khách hàng (`200 OK`)
- `GET /api/customers/{id}` — Lấy chi tiết khách hàng (`200 OK` / `404`)
- `POST /api/customers` — Tạo khách hàng mới (`201 Created` / `400` / `409`)
- `PUT /api/customers/{id}` — Cập nhật khách hàng (`200 OK` / `400` / `404` / `409`)

**Request mẫu (`POST /api/customers`):**
```json
{
  "customerCode": "KH-TL03",
  "name": "Công ty Cổ phần Logistics Tân Lập",
  "taxCode": "0315556677",
  "address": "88 Võ Văn Kiệt, Quận 1, TP.HCM",
  "representative": "Lê Quốc Tân",
  "contactInfo": "contact@tanlaplogistics.vn - 0903112233",
  "status": "Active"
}
```

### 4.2. Contract (`/api/contracts`)
- `GET /api/contracts` — Lấy danh sách hợp đồng (`200 OK`)
- `GET /api/contracts/{id}` — Lấy chi tiết hợp đồng (`200 OK` / `404`)
- `POST /api/contracts` — Tạo hợp đồng mới ở trạng thái `Draft` (`201 Created` / `400` / `409`)
- `PUT /api/contracts/{id}` — Cập nhật hợp đồng ở `Draft` hoặc `RevisionRequested` (`200 OK` / `400` / `404` / `409`)
- `POST /api/contracts/{id}/submit` — **US03: Gửi hợp đồng trình duyệt** (`200 OK` / `400` / `403` / `404` / `409`)
- `GET /api/contracts/{id}/submissions` — Xem lịch sử bản ghi trình duyệt của hợp đồng (`200 OK` / `404`)

**Request mẫu (`POST /api/contracts` — tạo Draft còn thiếu `AttachmentUrl`):**
```json
{
  "contractNo": "HD-2026-099",
  "customerId": 1,
  "startDate": "2026-12-10",
  "endDate": "2027-12-09",
  "value": 320000000,
  "paymentTerms": "Thanh toán trong vòng 15 ngày sau khi xuất hóa đơn.",
  "serviceTerms": "Dịch vụ vận chuyển và bốc xếp container tại cảng ABC.",
  "attachmentUrl": null
}
```

**Request mẫu (`POST /api/contracts/{id}/submit`):**
- Headers tùy chọn:
  - `Idempotency-Key: submit-hd-2026-099-01`
  - `X-User-Role: SalesStaff` *(mặc định `SalesStaff`; thử `Viewer` để kiểm tra `403`)*
- Body:
```json
{
  "comment": "Đã kiểm tra đầy đủ thông tin, kính trình duyệt hợp đồng."
}
```

**Response thành công (`200 OK`):**
```json
{
  "contractId": 2,
  "contractNo": "HD-2026-099",
  "status": "PendingApproval",
  "approvalId": "APR-20261203-A1B2C3",
  "submittedAt": "2026-12-03T03:15:00Z",
  "isDuplicate": false,
  "message": "Đã gửi hợp đồng trình duyệt thành công. Trạng thái chuyển từ Draft sang PendingApproval (mô phỏng khởi tạo luồng phê duyệt)."
}
```

### 4.3. Pricing (`/api/pricelists`)
- `GET /api/pricelists` — Lấy danh sách bảng giá kèm `PriceItems` (`200 OK`)
- `GET /api/pricelists/{id}` — Lấy chi tiết bảng giá (`200 OK` / `404`)
- `POST /api/pricelists` — Tạo bảng giá mới (`201 Created` / `400`)
- `GET /api/pricelists/{id}/items` — Xem danh sách `PriceItem` của bảng giá (`200 OK` / `404`)
- `POST /api/pricelists/{id}/items` — Thêm `PriceItem` vào bảng giá (`201 Created` / `400` / `404` / `409`)

**Request mẫu (`POST /api/pricelists/{id}/items`):**
```json
{
  "serviceCode": "VC-CONT40",
  "serviceName": "Vận chuyển container 40 feet nội cảng",
  "unit": "Container",
  "unitPrice": 1850000
}
```

---

## 5. Bảng đối chiếu US03 & CTR-01–03 với đoạn code xử lý

| Quy tắc / AC | Nội dung yêu cầu | File & Method xử lý | Hành vi kiểm chứng |
| --- | --- | --- | --- |
| **CTR-01** | Chỉ cho sửa hợp đồng ở `Draft` hoặc `RevisionRequested` | `Services/ContractBusinessRules.cs` (`CanEdit`) & `Services/ContractService.cs` (`UpdateAsync`) | Sửa hợp đồng ở `PendingApproval` → trả `409` (`CTR_01_INVALID_STATUS`), dữ liệu DB giữ nguyên |
| **CTR-02** | Chỉ gửi khi Customer hợp lệ (`Active`), ngày hiệu lực hợp lệ (`StartDate <= EndDate`), giá trị `> 0`, đủ nội dung & tệp bắt buộc | `Services/ContractBusinessRules.cs` (`ValidateCtr02ForSubmit`) & `Services/ContractService.cs` (`SubmitAsync`) | Thiếu bất kỳ điều kiện nào → trả `400` (`CTR_02_UNMET`) kèm danh sách lỗi; trạng thái vẫn là `Draft` |
| **CTR-03** | Không được chuyển thẳng `Draft` → `Approved`; submit chỉ chuyển sang `PendingApproval` | `Services/ContractBusinessRules.cs` (`IsDirectDraftToApproved`) & `Services/ContractService.cs` (`CreateAsync`, `UpdateAsync`, `SubmitAsync`) | Tạo/PUT với `status: "Approved"` → trả `409` (`CTR_03_DIRECT_APPROVAL_FORBIDDEN`); Submit hợp lệ → chuyển `PendingApproval` |
| **US03 – AC01** | Từ chối người dùng không có quyền gửi duyệt | `Services/ContractBusinessRules.cs` (`CanSubmitRole`) & `Services/ContractService.cs` (`SubmitAsync`) | Gửi header `X-User-Role: Viewer` → trả `403` (`UNAUTHORIZED_SUBMIT`), hợp đồng không đổi |
| **US03 – AC02** | Từ chối gửi hợp đồng không ở trạng thái `Draft` | `Services/ContractBusinessRules.cs` (`CanSubmitState`) & `Services/ContractService.cs` (`SubmitAsync`) | Gửi khi trạng thái không phải `Draft` → trả `409` (`CONTRACT_INVALID_STATE` / `CONTRACT_ALREADY_SUBMITTED`) |
| **US03 – AC03** | `CTR-02` chưa đạt → không tạo workflow, trả danh sách điều kiện thiếu | `Services/ContractService.cs` (`SubmitAsync`) & `Middleware/ApiExceptionMiddleware.cs` | Trả `400` với mảng `errors` liệt kê rõ các mục thiếu; bảng `ContractSubmissions` không tăng dòng |
| **US03 – AC04** | Hợp lệ → đổi sang `PendingApproval`, tạo bản ghi phê duyệt & lịch sử | `Services/ContractService.cs` (`SubmitAsync`) & `Repositories/ContractRepository.cs` (`AddSubmissionAndSaveAsync`) | Trả `200 OK` kèm `approvalId`; cập nhật `Contracts.Status = "PendingApproval"` và thêm 1 dòng vào `ContractSubmissions` |
| **US03 – AC05** | Gửi lặp cùng hợp đồng không tạo thêm bản ghi xử lý trùng | `Services/ContractService.cs` (`SubmitAsync`) & Unique Index `(ContractId, IdempotencyKey)` trong `Data/QtkdDbContext.cs` | Gửi lặp cùng `Idempotency-Key` trả lại `approvalId` cũ (`isDuplicate: true`); gửi lặp không cùng key trả `409`; số dòng `ContractSubmissions` vẫn là 1 |

---

## 6. Luồng demo đầy đủ Tuần 06 (Thành công & Thất bại)

1. **Tạo Customer mới:** `POST /api/customers` → `201 Created` (ghi nhận `customerId`).
2. **Tạo Contract ở trạng thái `Draft` (cố ý để trống `attachmentUrl`):** `POST /api/contracts` → `201 Created` (ghi nhận `contractId`, trạng thái `Draft`).
3. **Thử vi phạm `CTR-03`:** `PUT /api/contracts/{id}` với `"status": "Approved"` → `409 Conflict` (`CTR_03_DIRECT_APPROVAL_FORBIDDEN`).
4. **Thử gửi duyệt khi thiếu tệp đính kèm (`CTR-02` / `AC03`):** `POST /api/contracts/{id}/submit` → `400 Bad Request` (`CTR_02_UNMET`), kiểm tra `GET /api/contracts/{id}` vẫn là `Draft`.
5. **Bổ sung dữ liệu thiếu (`CTR-01` hợp lệ ở `Draft`):** `PUT /api/contracts/{id}` bổ sung `"attachmentUrl": "https://docs.abc-port.vn/contracts/hd-2026-099.pdf"` → `200 OK`.
6. **Gửi duyệt lại với `Idempotency-Key` (`AC04` thành công):** `POST /api/contracts/{id}/submit` → `200 OK`, trả về `status: "PendingApproval"` và `approvalId`.
7. **Thử gửi lặp lần 2 (`AC05`):**
   - Cùng `Idempotency-Key` → `200 OK`, `isDuplicate: true`, cùng `approvalId` cũ.
   - Khác `Idempotency-Key` (hoặc không có key) → `409 Conflict` (`CONTRACT_ALREADY_SUBMITTED`).
   - Gọi `GET /api/contracts/{id}/submissions` → xác nhận chỉ có đúng **1** bản ghi.
8. **Thử sửa hợp đồng khi đang ở `PendingApproval` (`CTR-01` từ chối):** `PUT /api/contracts/{id}` → `409 Conflict` (`CTR_01_INVALID_STATUS`), dữ liệu không đổi.
9. **Kiểm tra Pricing:** `POST /api/pricelists`, `POST /api/pricelists/{id}/items` (đơn giá `<= 0` → `400`, đơn giá hợp lệ → `201`).
10. **Đối chiếu PostgreSQL (pgAdmin):** Truy vấn `"Contracts"` và `"ContractSubmissions"` để xác nhận trạng thái `PendingApproval` và đúng 1 dòng lịch sử duyệt.
