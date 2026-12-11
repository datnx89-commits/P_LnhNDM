# ExamFlow (.NET 8 + Angular 22)

**ExamFlow** là nền tảng web EdTech quản lý nguyên đề thi, phiếu bài tập và kho ôn luyện cho Giảng viên, Sinh viên và Quản trị viên.

- **API hiện tại:** `.NET 8` Web API với controller trả dữ liệu mẫu cho Swagger và FE Angular (`ExamFlow/ExamFlow.API`).
- **Frontend:** `Angular 22` (Standalone Components) — **Feature-based Architecture + Lazy Loading** (`examflow-web/`).
- **Backend thật dự kiến:** các tầng Domain, Application, Infrastructure và SQL Server. API mẫu hiện không kết nối database.

---

## 1. Cấu trúc Repository

```text
P_LnhNDM/
├── ExamFlow/                      # Backend (.NET 8 Web API)
│   ├── ExamFlow.sln
│   ├── ExamFlow.Domain/           # Entities (22 bảng/view scaffold từ SQL Server)
│   ├── ExamFlow.Application/      # DTOs (theo nhóm chức năng), Interfaces (IRepositories, IServices)
│   ├── ExamFlow.Infrastructure/   # ExamFlowDbContext, Implement (Repositories, Services)
│   ├── ExamFlow.API/              # Controllers, Program.cs (DI tập trung, CORS, Swagger)
│   └── ExamFlow.Tests/            # Unit Test project (xUnit)
│
├── examflow-web/                  # Frontend (Angular 22 Standalone)
│   ├── angular.json
│   ├── package.json
│   ├── tsconfig.json              # Path aliases: @core/*, @shared/*, @layouts/*, @features/*, @env/*
│   └── src/
│       ├── environments/          # environment.ts, environment.development.ts
│       └── app/
│           ├── core/              # guards/, interceptors/, services/, models/
│           ├── shared/            # components/, pipes/, utils/
│           ├── layouts/           # public-layout/, app-shell-layout/
│           └── features/          # landing/, auth/, share/, account/, lecturer/, student/, admin/
│
└── README.md
```

---

## 2. Kiến trúc & Quy trình code chuẩn

### Backend thật dự kiến (`ExamFlow/`)
- API hiện tại chỉ có `Mock...Controller`; mỗi controller tự trả JSON mẫu, không gọi service hay database. Các request ghi không lưu thay đổi.
- **Luồng gọi:** `API (Controller)` → `I*Service` → `Implement/Services` → `I*Repository` → `Implement/Repositories` → `ExamFlowDbContext` → `SQL Server`.
- **Quy trình code 1 tính năng (từ trong ra ngoài):**
  `Entity` → `DTO` → `IRepository` → `Repository` → `IService` → `Service` → `Controller` → `DI (Program.cs)`
- **Quy tắc chính:**
  - **S (SRP):** `Controller` chỉ lo HTTP; `Service` chỉ lo business logic; `Repository` chỉ lo truy vấn `ExamFlowDbContext`.
  - **D (DIP):** `Controller` chỉ inject `I*Service`; `Service` chỉ inject `I*Repository` (không inject `ExamFlowDbContext`). Toàn bộ DI đăng ký tại `ExamFlow.API/Program.cs`.
  - Không trả trực tiếp `Entity` ra API; tách riêng `*RequestDto` và `*ResponseDto`.
  - Dùng `.AsNoTracking()` cho các query chỉ đọc và truyền `CancellationToken` cho mọi hàm `async`.

### Frontend (`examflow-web/`)
- **4 vùng rõ ràng:** `core/` (singleton toàn app), `shared/` (UI thuần tái sử dụng), `layouts/` (khung trang), `features/` (lazy-loaded theo miền/vai trò).
- **Quy tắc chính:**
  - Không import chéo giữa 2 thư mục con trong `features/`.
  - Mọi feature load qua `loadChildren` / `loadComponent` trong `app.routes.ts`.
  - Không hardcode URL backend — luôn đọc từ `@env/environment`.

---

## 3. Yêu cầu môi trường & Cách chạy dự án

### Yêu cầu môi trường
- **.NET 8 SDK** (`8.0.x`)
- **Node.js LTS** (đã kèm `npm`)
- **Visual Studio 2022** / Rider / VS Code

### Bước 1: Chạy Mock API (`ExamFlow.API`)
Mở terminal tại thư mục gốc repository (`P_LnhNDM/`):

```powershell
dotnet run --project ExamFlow/ExamFlow.API --launch-profile http
```

- API chạy tại: `http://localhost:5238`
- Swagger UI: `http://localhost:5238/swagger`
- CORS đã cấu hình sẵn cho `http://localhost:4200`.

### Bước 2: Chạy Frontend (`examflow-web`)
Mở terminal thứ hai:

```powershell
cd examflow-web
npm install
npm start
```

- Ứng dụng Angular chạy tại: `http://localhost:4200`
- *(Trên Windows, nếu PowerShell chặn chạy `.ps1`, dùng `npm.cmd install` và `npm.cmd start`.)*

---

## 4. Các lệnh thường dùng cho Team

### Scaffold lại Database (Database-First)
Khi SQL Server có thay đổi bảng/cột, mở terminal tại `ExamFlow/ExamFlow.Infrastructure` và chạy:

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

> **Lưu ý sau khi scaffold:** Do folder chứa `ExamFlowDbContext` tên là `DbContext`, nếu EF Core sinh ra `: DbContext` bị trùng tên namespace, kiểm tra lại dòng khai báo class là `: Microsoft.EntityFrameworkCore.DbContext`.

### Tạo file nhanh bằng Angular CLI (trong `examflow-web/`)
```powershell
npx.cmd ng generate component features/lecturer/pages/dashboard
npx.cmd ng generate service features/lecturer/services/lecturer-exam-api
npx.cmd ng generate guard core/guards/auth --functional
npx.cmd ng generate interceptor core/interceptors/auth --functional
```

---

## 5. Checklist trước khi push Git
- Backend build sạch 0 error:
  ```powershell
  dotnet build ExamFlow/ExamFlow.sln
  ```
- Frontend build sạch 0 error:
  ```powershell
  cd examflow-web
  npm.cmd run build
  ```
- Không commit thư mục build (`bin/`, `obj/`, `node_modules/`, `dist/`).
- Đặt tên file nhất quán:
  - BE: `XxxRequestDto`, `XxxResponseDto`, `IXxxRepository`, `XxxRepository`, `IXxxService`, `XxxService`, `XxxController`.
  - FE: `kebab-case` (`dashboard.ts`, `auth-guard.ts`, `auth-interceptor.ts`, `*.model.ts`, `*.routes.ts`).
