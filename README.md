# QTKD — Hệ thống Quản trị Kinh doanh (Phase 2 · Tuần 05–06)

Project **ASP.NET Core Web API (.NET 10)** kết nối **PostgreSQL** bằng **Entity Framework Core**, xây dựng hệ thống Quản trị Kinh doanh (Công ty ABC — dịch vụ logistics & khai thác cảng) xuyên suốt Phase 2 trên cùng một Git repository.

- **Git Repository:** https://github.com/QUOCBAO1402/qtkd-phase2
- **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · EF Core 10 · PostgreSQL · Swagger (Swashbuckle)
- **Tiến trình thực hiện:**
  - **Tuần 05:** Khởi tạo solution phân tầng, 4 entity (`Customer`, `Contract`, `PriceList`, `PriceItem`), migration `InitialCreate`, seed dữ liệu mẫu và API đọc dữ liệu.
  - **Tuần 06 (hiện tại):** Mở rộng chức năng tạo/cập nhật cho **Customer**, **Contract**, **Pricing** (`PriceList` / `PriceItem`), bổ sung migration `AddContractSubmissions` và hoàn thiện nghiệp vụ **US03 — Gửi hợp đồng trình duyệt** kèm các quy tắc `CTR-01`, `CTR-02`, `CTR-03` và `AC01–AC05`.

---

## 1. Cấu trúc Repository

```text
.
├── QTKD.sln
├── README.md
├── .gitignore
├── docs/
│   ├── architecture.md       # Sơ đồ thành phần solution, ERD và đối chiếu Phase 1
│   ├── api-and-us03.md       # Danh sách API mẫu, đặc tả US03/AC01–AC05 & bảng đối chiếu CTR-01–03
│   └── verify-db.sql         # Câu lệnh SQL kiểm tra bảng, PK/FK và dữ liệu trong PostgreSQL
└── src/
    └── QTKD.Api/
        ├── Controllers/      # CustomersController, ContractsController, PriceListsController
        ├── DTOs/             # Request/Response DTO cho Customer, Contract, Submit, PriceList
        ├── Services/         # CustomerService, ContractService, PriceListService, ContractBusinessRules
        ├── Repositories/     # CustomerRepository, ContractRepository, PriceListRepository
        ├── Models/           # Customer, Contract, ContractSubmission, PriceList, PriceItem, QtkdStatuses
        ├── Exceptions/       # ValidationException, ForbiddenException, NotFoundException, ConflictException
        ├── Data/             # QtkdDbContext, QtkdDbSeeder
        ├── Middleware/       # ApiExceptionMiddleware (chuẩn hóa JSON lỗi 400/403/404/409/500)
        ├── Migrations/       # InitialCreate, AddContractSubmissions
        ├── QTKD.Api.http     # Bộ request demo đầy đủ Tuần 06
        └── Program.cs
```

- Kiến trúc phân tầng & ERD: [docs/architecture.md](docs/architecture.md)
- Tài liệu API, US03 (`AC01–AC05`), giả định/giới hạn & bảng đối chiếu `CTR-01–03`: [docs/api-and-us03.md](docs/api-and-us03.md)

---

## 2. Yêu cầu môi trường

- **.NET SDK 10** (`dotnet --version`)
- **PostgreSQL** (đang chạy trên cổng `5432`)
- **EF Core CLI tool** (nếu chưa cài):

```powershell
dotnet tool install --global dotnet-ef --version 10.0.3
```

---

## 3. Hướng dẫn cấu hình & chạy trên máy mới

### Bước 1: Tạo database trong PostgreSQL
Tạo database trống tên `qtkd_db` trong **pgAdmin** hoặc **psql**:

```sql
CREATE DATABASE qtkd_db;
```

### Bước 2: Cấu hình chuỗi kết nối PostgreSQL qua User Secrets (không lưu mật khẩu lên Git)
Tại thư mục gốc repository (thay `MAT_KHAU_CUA_BAN` bằng mật khẩu PostgreSQL trên máy của bạn):

```powershell
dotnet user-secrets set "ConnectionStrings:QtkdDb" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=MAT_KHAU_CUA_BAN" --project src/QTKD.Api
```

### Bước 3: Áp dụng toàn bộ EF Core Migrations (`InitialCreate` + `AddContractSubmissions`)

```powershell
dotnet ef database update --project src/QTKD.Api --startup-project src/QTKD.Api
```

### Bước 4: Khởi động Web API

```powershell
dotnet run --project src/QTKD.Api
```

Mở **Swagger UI** tại `http://localhost:5095/swagger`. Khi database đang trống, `QtkdDbSeeder` tự động nạp 2 Customer (*Công ty Minh Phát*, *Công ty TNHH Vận tải Hải Đăng*), 1 Contract `Draft` (`HD-2026-018`, chưa có `AttachmentUrl`) và 1 `PriceList` có 2 `PriceItem`.

---

## 4. Tóm tắt API Tuần 06

| Nhóm | Method | Endpoint | Chức năng & quy tắc chính |
| --- | --- | --- | --- |
| **Customer** | `GET` | `/api/customers` | Xem danh sách khách hàng |
| **Customer** | `GET` | `/api/customers/{id}` | Xem chi tiết khách hàng |
| **Customer** | `POST` | `/api/customers` | Tạo khách hàng (validate mã, tên, MST, không trùng `CustomerCode`) |
| **Customer** | `PUT` | `/api/customers/{id}` | Cập nhật khách hàng |
| **Contract** | `GET` | `/api/contracts` | Xem danh sách hợp đồng |
| **Contract** | `GET` | `/api/contracts/{id}` | Xem chi tiết hợp đồng |
| **Contract** | `POST` | `/api/contracts` | Tạo hợp đồng `Draft` (kiểm tra Customer `Active`, ngày hiệu lực, cấm `Approved` theo `CTR-03`) |
| **Contract** | `PUT` | `/api/contracts/{id}` | Cập nhật hợp đồng (`CTR-01`: chỉ sửa ở `Draft`/`RevisionRequested`; `CTR-03`: cấm đổi thẳng `Approved`) |
| **Contract** | `POST` | `/api/contracts/{id}/submit` | **US03:** Gửi hợp đồng trình duyệt (`AC01–AC05`, `CTR-02`, `CTR-03`, hỗ trợ `Idempotency-Key` & `X-User-Role`) |
| **Contract** | `GET` | `/api/contracts/{id}/submissions` | Xem lịch sử bản ghi phê duyệt mô phỏng của hợp đồng |
| **Pricing** | `GET` / `POST` | `/api/pricelists` | Xem danh sách / tạo mới bảng giá (kiểm tra `PRC-02` ngày hiệu lực) |
| **Pricing** | `GET` | `/api/pricelists/{id}` | Xem chi tiết bảng giá kèm `PriceItems` |
| **Pricing** | `GET` / `POST` | `/api/pricelists/{id}/items` | Xem / thêm `PriceItem` (kiểm tra `UnitPrice > 0`, không trùng `ServiceCode` trong cùng bảng giá) |

Xem chi tiết request/response mẫu, luồng demo thành công/thất bại và bảng đối chiếu `US03 / CTR-01–03` tại [docs/api-and-us03.md](docs/api-and-us03.md).
