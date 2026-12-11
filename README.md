# QTKD — Hệ thống Quản trị Kinh doanh (Phase 2 · Tuần 05–07)

Project **ASP.NET Core Web API (.NET 10)** kết nối **PostgreSQL** bằng **Entity Framework Core** kèm bộ kiểm thử tự động **xUnit**, xây dựng xuyên suốt Phase 2 trên cùng một Git repository.

- **Git Repository:** https://github.com/QUOCBAO1402/qtkd-phase2
- **Công nghệ:** C# · .NET 10 · ASP.NET Core Web API · EF Core 10 · PostgreSQL · Swagger · xUnit
- **Tiến trình xuyên suốt 3 tuần:**
  - **Tuần 05:** Khởi tạo solution phân tầng, 4 entity (`Customer`, `Contract`, `PriceList`, `PriceItem`), migration `InitialCreate`, seed dữ liệu mẫu và API đọc dữ liệu.
  - **Tuần 06:** Hoàn thiện API cho **Customer**, **Contract (US03 & `CTR-01..03`, `AC01–AC05`)**, **Pricing**, bổ sung migration `AddContractSubmissions` và tài liệu API/đối chiếu.
  - **Tuần 07 (hoàn thiện):** Tạo project xUnit `tests/QTKD.Tests` tách riêng **Unit Test** và **Integration Test** (dùng database kiểm thử riêng), tự động hóa **8/8 `TC01–TC08`**, phát hiện & sửa lỗi ngày hiệu lực mặc định (`commit 2482154`) và xuất minh chứng `.trx`.

---

## 1. Cấu trúc Repository

```text
.
├── QTKD.sln
├── README.md
├── .gitignore
├── docs/
│   ├── architecture.md               # Sơ đồ thành phần solution, ERD & đối chiếu Phase 1
│   ├── api-and-us03.md               # Danh sách API mẫu, đặc tả US03/AC01–AC05 & bảng đối chiếu CTR-01–03
│   ├── test-report.md                # Bảng kết quả TC01–TC08, báo cáo lỗi đã sửa & minh chứng kiểm thử
│   ├── test-results/
│   │   └── th7-test-results.trx      # File kết quả chạy dotnet test (37/37 Passed)
│   └── verify-db.sql                 # Câu lệnh SQL đối chiếu nhanh trong PostgreSQL
├── src/
│   └── QTKD.Api/                     # ASP.NET Core Web API (Controllers, Services, Repositories, Data, Migrations...)
└── tests/
    └── QTKD.Tests/
        ├── UnitTests/
        │   └── ContractBusinessRulesTests.cs
        └── IntegrationTests/
            ├── QtkdWebApplicationFactory.cs
            └── QtkdApiIntegrationTests.cs
```

---

## 2. Yêu cầu môi trường

- **.NET SDK 10** (`dotnet --version`)
- **PostgreSQL** (đang chạy trên cổng `5432`)
- **EF Core CLI tool** (nếu chưa cài):

```powershell
dotnet tool install --global dotnet-ef --version 10.0.3
```

---

## 3. Quy trình Demo cuối (`clone → cấu hình → migration → chạy API → chạy test`)

### Bước 1: Clone repository
```powershell
git clone https://github.com/QUOCBAO1402/qtkd-phase2.git
cd qtkd-phase2
```

### Bước 2: Tạo database PostgreSQL & cấu hình User Secrets (không lưu mật khẩu lên Git)
Tạo database trống tên `qtkd_db` trong **pgAdmin** (hoặc `psql`), sau đó lưu chuỗi kết nối bằng User Secrets *(thay `MAT_KHAU_CUA_BAN` bằng mật khẩu máy của bạn)*:

```powershell
dotnet user-secrets set "ConnectionStrings:QtkdDb" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=MAT_KHAU_CUA_BAN" --project src/QTKD.Api
```

### Bước 3: Khôi phục gói NuGet & Áp dụng EF Core Migrations (`InitialCreate` + `AddContractSubmissions`)
```powershell
dotnet restore
dotnet ef database update --project src/QTKD.Api --startup-project src/QTKD.Api
```

### Bước 4: Khởi động Web API & kiểm thử trên Swagger
```powershell
dotnet run --project src/QTKD.Api
```
Mở **Swagger UI** tại `http://localhost:5095/swagger` để kiểm tra lại toàn bộ luồng Tuần 06 (tạo Customer → tạo Contract Draft → gửi khi thiếu dữ liệu `400` → bổ sung qua `PUT` → gửi lại thành công `200 PendingApproval` → gửi lặp không tạo trùng → sửa ở `PendingApproval` bị chặn `409`).

### Bước 5: Chạy toàn bộ bộ kiểm thử tự động xUnit (`Unit Tests` + `Integration Tests`)
```powershell
dotnet test QTKD.sln
```
Hoặc xuất file kết quả `.trx`:
```powershell
dotnet test QTKD.sln --logger "trx;LogFileName=th7-test-results.trx" --results-directory "docs/test-results"
```
> Integration tests sử dụng **database kiểm thử SQLite in-memory riêng biệt** (`QtkdWebApplicationFactory`), hoàn toàn không chạm tới database `qtkd_db` chính.

---

## 4. Tài liệu chi tiết kèm theo
- Kiến trúc & ERD: [docs/architecture.md](docs/architecture.md)
- Tài liệu API, US03 (`AC01–AC05`) & bảng đối chiếu `CTR-01–03`: [docs/api-and-us03.md](docs/api-and-us03.md)
- Báo cáo kiểm thử (`TC01–TC08`), lỗi đã sửa & minh chứng `.trx`: [docs/test-report.md](docs/test-report.md)
