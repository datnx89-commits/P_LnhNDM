# ExamFlow (.NET 8)

ExamFlow xây dựng trên **.NET 8**. Hiện tại `ExamFlow.API` chỉ có các controller trả dữ liệu mẫu để thử HTTP và Swagger; `ExamFlow.Web` là Frontend ASP.NET Core MVC. Các project Domain, Application, Infrastructure vẫn nằm trong solution nhưng API mẫu không gọi service hoặc database.

---

## 1. Kiến trúc tổng quan & Sơ đồ luồng chạy

Toàn bộ source code của solution `ExamFlow.sln` được đặt gọn trong thư mục `ExamFlow/`, gồm **6 project**:

```text
├── ExamFlow/
│   ├── ExamFlow.sln
│   ├── ExamFlow.Domain           # Tầng lõi: Entities ánh xạ từ SQL Server (không phụ thuộc tầng nào)
│   ├── ExamFlow.Application      # Tầng ứng dụng: DTOs, IRepositories, IServices (chỉ phụ thuộc Domain)
│   ├── ExamFlow.Infrastructure   # Tầng hạ tầng: ExamFlowDbContext, Implement Repositories & Services
│   ├── ExamFlow.API              # Mock REST API: Controllers, Swagger
│   ├── ExamFlow.Web              # Frontend ASP.NET Core MVC: gọi API từ ExamFlow.API qua HttpClient
│   └── ExamFlow.Tests            # Unit Test / Integration Test (xUnit)
├── .gitignore
└── README.md
```

### Luồng phụ thuộc (Dependency Flow)

```text
ExamFlow.API  ──────────► ExamFlow.Application (DTO xác thực)

ExamFlow.Web  ──────────► ExamFlow.Application ──────────────► ExamFlow.Domain
(FE chỉ dùng chung DTO, TUYỆT ĐỐI không tham chiếu Infrastructure/DbContext)
```

### Luồng xử lý 1 Request (Runtime Flow)

```text
[ExamFlow.Web (FE)] ──HTTP Request──► [ExamFlow.API - Mock Controller]
                    ◄──JSON mẫu───── (không gọi service hoặc database)
```

---

## 2. Nhiệm vụ chi tiết của từng tầng

| Tầng / Project | Thư mục chính | Vai trò & Quy tắc |
|---|---|---|
| **ExamFlow.Domain** | `Entities/` | Chứa các class Entity (scaffold từ SQL Server). Không chứa logic DB, không tham chiếu project khác. |
| **ExamFlow.Application** | `DTOs/`<br>`Interfaces/IRepositories/`<br>`Interfaces/IServices/` | Định nghĩa hợp đồng (contract): DTO nhận/trả dữ liệu và Interface cho Repository, Service. Không chứa code EF Core hay SQL. |
| **ExamFlow.Infrastructure** | `DbContext/`<br>`Implement/Repositories/`<br>`Implement/Services/` | Chứa `ExamFlowDbContext` và phần cài đặt chi tiết cho `IRepository`, `IService`. Sử dụng EF Core SQL Server & JWT. |
| **ExamFlow.API** | `Controllers/`<br>`Program.cs` | API mẫu cho FE và Swagger. Mỗi controller tự trả dữ liệu mẫu, không gọi Service hoặc SQL Server. |
| **ExamFlow.Web** | `Controllers/`, `Models/`, `Views/`, `wwwroot/` | Giao diện web MVC (FE). Gọi dữ liệu từ `ExamFlow.API` thông qua `HttpClient` / `IHttpClientFactory`, không gọi trực tiếp xuống Database. |
| **ExamFlow.Tests** | `*Tests.cs` | Viết unit test cho Service/Controller bằng xUnit (dễ mock nhờ các interface ở `Application`). |

---

## 3. Định hướng khi triển khai backend thật sau này

Luôn code theo thứ tự từ **trong ra ngoài** (từ dữ liệu → logic → API → giao diện):

> **Quy trình chuẩn:** `Entity` → `DTO` → `IRepository` → `Repository` → `IService` → `Service` → `Controller` → `DI (Program.cs)` → `Web (FE)`

Dưới đây là các tầng đang có trong solution để đồng đội tham khảo khi triển khai backend thật. Hiện API chỉ chứa controller mẫu.

### Bước 1: Kiểm tra Entity ở `ExamFlow.Domain/Entities`
- Kiểm tra entity tương ứng trong `ExamFlow.Domain/Entities/` (ví dụ `Subject.cs`).
- Nếu database có thay đổi bảng/cột, scaffold lại theo hướng dẫn ở Mục 6.

### Bước 2: Tạo DTO ở `ExamFlow.Application/DTOs`
Không trả trực tiếp Entity ra API (tránh lộ cấu trúc DB và lỗi vòng lặp JSON navigation property).
- Ví dụ: `ExamFlow.Application/DTOs/SubjectDto.cs`
  ```csharp
  public class SubjectDto
  {
      public long Id { get; set; }
      public string? Code { get; set; }
      public string Name { get; set; } = null!;
      public bool IsHidden { get; set; }
  }
  ```

### Bước 3: Tạo Interface Repository ở `ExamFlow.Application/Interfaces/IRepositories`
Khai báo các hàm làm việc với dữ liệu cho tầng Application/Service sử dụng.
- Ví dụ: `ISubjectRepository.cs`
  ```csharp
  public interface ISubjectRepository
  {
      Task<List<Subject>> GetAllAsync(CancellationToken cancellationToken = default);
  }
  ```

### Bước 4: Implement Repository ở `ExamFlow.Infrastructure/Implement/Repositories`
Chỉ làm việc với `ExamFlowDbContext` (truy vấn EF Core, `AsNoTracking()` cho lệnh đọc, `SaveChangesAsync()` cho lệnh ghi). Không viết business logic ở đây.
- Ví dụ: `SubjectRepository.cs`

### Bước 5: Tạo Interface Service ở `ExamFlow.Application/Interfaces/IServices`
Khai báo nghiệp vụ trả về DTO cho Controller gọi.
- Ví dụ: `ISubjectService.cs`
  ```csharp
  public interface ISubjectService
  {
      Task<List<SubjectDto>> GetAllAsync(CancellationToken cancellationToken = default);
  }
  ```

### Bước 6: Implement Service ở `ExamFlow.Infrastructure/Implement/Services`
Inject `IRepository` (không inject `ExamFlowDbContext` trực tiếp vào Service). Xử lý nghiệp vụ, kiểm tra điều kiện, validate logic và map `Entity <-> DTO`.
- Ví dụ: `SubjectService.cs`

### Bước 7: Tạo Controller ở `ExamFlow.API/Controllers`
Inject `IService`. Controller chỉ nhận HTTP request, kiểm tra `ModelState` (nếu có), gọi Service và trả `Ok(...)`, `CreatedAtAction(...)`, `NotFound()`, `BadRequest(...)`, v.v.
- Khi triển khai thật, thay action mẫu của `MockSubjectsController.cs` bằng controller gọi service.

### Bước 8: Đăng ký DI trong `ExamFlow.API/Program.cs`
Khi triển khai backend thật, đăng ký các cặp `Interface -> Implementation` trong DI container của `ExamFlow.API/Program.cs`:
```csharp
// Dependency Injection: Repositories & Services
builder.Services.AddScoped<ISubjectRepository, SubjectRepository>();
builder.Services.AddScoped<ISubjectService, SubjectService>();
```

### Bước 9: Gọi API từ Frontend (`ExamFlow.Web`)
Trong `ExamFlow.Web`:
1. Cấu hình base URL của `ExamFlow.API` trong `ExamFlow.Web/appsettings.json` (ví dụ `https://localhost:7142` hoặc `http://localhost:5238`).
2. Đăng ký `HttpClient` (qua `builder.Services.AddHttpClient(...)`) trong `ExamFlow.Web/Program.cs`.
3. Tạo API client service hoặc gọi trực tiếp qua `IHttpClientFactory` trong Controller của `ExamFlow.Web`, nhận dữ liệu bằng các DTO ở `ExamFlow.Application/DTOs` rồi truyền xuống `View`.
4. Nếu API có `[Authorize]`, đính kèm header `Authorization: Bearer <jwt_token>` khi gọi từ Web.

---

## 4. Nguyên tắc SOLID khi triển khai backend thật

Khi đóng góp code vào ExamFlow, cả team cần tuân thủ **5 nguyên tắc SOLID**:

1. **S — Single Responsibility Principle (Đơn trách nhiệm)**
   - **Repository**: chỉ truy xuất database (`ExamFlowDbContext`).
   - **Service**: chỉ xử lý business logic và chuyển đổi `Entity <-> DTO`.
   - **Controller**: chỉ tiếp nhận HTTP request và trả HTTP response.
   - **Web (FE)**: chỉ lo giao diện và gọi API, không dính dáng tới SQL/DbContext.

2. **O — Open/Closed Principle (Đóng với sửa đổi, mở với mở rộng)**
   - Khi cần thêm luồng xử lý mới (ví dụ gửi email/xuất file theo định dạng mới), hãy tạo class implement mới theo interface thay vì nhồi `if/else` sửa code cũ đang chạy ổn định.

3. **L — Liskov Substitution Principle (Thay thế Liskov)**
   - Mọi class implement `IService` hoặc `IRepository` phải tuân thủ đúng hợp đồng của interface đó (kiểu trả về, hành vi, không ném exception bất ngờ trái hợp đồng), để có thể thay thế bằng implementation khác hoặc Mock khi viết Unit Test.

4. **I — Interface Segregation Principle (Phân tách Interface)**
   - Tách interface nhỏ gọn theo từng domain/chức năng (`ISubjectRepository`, `IExamRepository`, `IAuthService`...) thay vì tạo 1 interface khổng lồ bắt mọi class phải implement những hàm không dùng đến.

5. **D — Dependency Inversion Principle (Đảo ngược phụ thuộc)**
   - `Controller` phụ thuộc vào `IService` (abstraction), **không** phụ thuộc vào `Service` (concrete).
   - `Service` phụ thuộc vào `IRepository` (abstraction), **không** phụ thuộc vào `Repository` hay `ExamFlowDbContext`.
   - Việc ghép nối concrete class nằm tập trung tại DI Container trong `ExamFlow.API/Program.cs`.

---

## 5. Cách chạy dự án sau khi Pull code

### Yêu cầu môi trường
- **.NET 8 SDK** (`8.0.x`)
- **Visual Studio 2022** (hoặc Rider / VS Code)

### Chạy Backend (`ExamFlow.API`)
1. Mở `ExamFlow/ExamFlow.sln` bằng Visual Studio 2022.
2. Chuột phải vào **`ExamFlow.API`** → chọn **Set as Startup Project**.
3. Nhấn **F5** (hoặc **Ctrl + F5**): trình duyệt sẽ tự động mở thẳng **Swagger UI** (`/swagger`).
   - Có thể test ngay API mẫu `GET /api/subjects`.

### Chạy song song cả Backend và Frontend (khi làm FE)
- Trong Visual Studio: chuột phải vào Solution `ExamFlow` → **Configure Startup Projects...** → chọn **Multiple startup projects** → đặt **Start** cho cả `ExamFlow.API` và `ExamFlow.Web`.

### Thử endpoint mẫu trên Swagger khi chưa có backend logic

Các controller `Mock...Controller` trong `ExamFlow.API/Controllers` trả JSON mẫu trực tiếp, đúng cấu trúc FE đang đọc. Không cần bật công tắc, đăng ký service nghiệp vụ, DbContext hoặc kết nối SQL Server.

Mở hai terminal tại thư mục gốc repository:

```powershell
dotnet run --project ExamFlow/ExamFlow.API --launch-profile http
```

Mở `http://localhost:5238/swagger`, chọn một endpoint, bấm **Try it out**. Ví dụ `GET /api/student/dashboard` trả các số liệu mẫu. Login mẫu chấp nhận mật khẩu bất kỳ; email bắt đầu bằng `admin` hoặc `lecturer` cho vai trò tương ứng, còn lại là `STUDENT`.

Terminal thứ hai để FE dùng cùng API (BaseUrl đã được đặt trong `ExamFlow.Web/appsettings.Development.json`):

```powershell
dotnet run --project ExamFlow/ExamFlow.Web --launch-profile http
```

Ba trang `/student/dashboard`, `/lecturer/dashboard` và `/admin/dashboard` đã lấy các thẻ số liệu từ mock API qua service của FE. Những trang và vùng giao diện khác còn dùng nội dung tĩnh trong Razor; có client service và endpoint mẫu chưa đồng nghĩa mọi View đã kết nối dữ liệu.

Các request ghi (`POST`, `PUT`, `PATCH`, `DELETE`) chỉ trả phản hồi mẫu; thay đổi **không được lưu** và lần gọi `GET` tiếp theo vẫn trả dữ liệu ban đầu. API hiện chỉ có controller mẫu; khi triển khai backend thật, thay các action mẫu bằng logic thật.

---

## 6. Các lệnh & Quy ước hay dùng cho Team

### Scaffold lại Database (Database-First)
Khi SQL Server có thay đổi bảng/cột, mở terminal tại thư mục `ExamFlow/ExamFlow.Infrastructure` và chạy:
```powershell
dotnet ef dbcontext scaffold "Name=ConnectionStrings:DefaultConnection" Microsoft.EntityFrameworkCore.SqlServer `
  --startup-project "..\ExamFlow.API" `
  --output-dir "..\ExamFlow.Domain\Entities" `
  --namespace "ExamFlow.Domain.Entities" `
  --context ExamFlowDbContext `
  --context-dir "DbContext" `
  --context-namespace "ExamFlow.Infrastructure.DbContext" `
  --no-onconfiguring `
  --force
```
> **Lưu ý sau khi scaffold:** Do folder chứa `ExamFlowDbContext` tên là `DbContext`, nếu EF Core sinh ra `: DbContext` bị trùng tên namespace, hãy kiểm tra dòng khai báo class là `: Microsoft.EntityFrameworkCore.DbContext`.

### Quy ước chung khi code & push Git
- **Không** sửa tay các file bên trong `bin/`, `obj/`, `.vs/` (đã được `.gitignore` bỏ qua).
- Đặt tên file & class nhất quán: `XxxDto`, `IXxxRepository`, `XxxRepository`, `IXxxService`, `XxxService`, `XxxController`.
- Luôn chạy `dotnet build ExamFlow.sln` (0 Error) trước khi push code lên Git.
- Không hardcode connection string hay JWT Secret Key trong code C#; luôn đọc từ `IConfiguration` (`appsettings.json` / User Secrets).
