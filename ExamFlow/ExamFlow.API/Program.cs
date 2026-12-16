using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using ExamFlow.API.Middleware;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ExamFlowDbContext>(options => options.UseSqlServer(connectionString));

// Dependency Injection: Repositories (TV1)
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();
builder.Services.AddScoped<IVerificationTokenRepository, VerificationTokenRepository>();
builder.Services.AddScoped<IUserOauthAccountRepository, UserOauthAccountRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();

// Dependency Injection: Repositories (TV2)
builder.Services.AddScoped<IExamAuthoringRepository, ExamAuthoringRepository>();
builder.Services.AddScoped<IHeaderTemplateRepository, HeaderTemplateRepository>();
builder.Services.AddScoped<IPrintLayoutPresetRepository, PrintLayoutPresetRepository>();

// Dependency Injection: Repositories (TV3 + Catalog)
builder.Services.AddScoped<ICatalogRepository, CatalogRepository>();
builder.Services.AddScoped<ILecturerDashboardRepository, LecturerDashboardRepository>();
builder.Services.AddScoped<IFolderRepository, FolderRepository>();
builder.Services.AddScoped<ILecturerExamRepository, LecturerExamRepository>();
builder.Services.AddScoped<IExamCollectionRepository, ExamCollectionRepository>();
builder.Services.AddScoped<ITrashRepository, TrashRepository>();
builder.Services.AddScoped<ILecturerErrorReportRepository, LecturerErrorReportRepository>();

// Dependency Injection: Repositories (TV5 - Admin & Catalog)
builder.Services.AddScoped<IAdminUnitOfWork, AdminUnitOfWork>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
builder.Services.AddScoped<IAdminCategoryRepository, AdminCategoryRepository>();
builder.Services.AddScoped<IAdminModerationRepository, AdminModerationRepository>();
builder.Services.AddScoped<IAdminErrorReportRepository, AdminErrorReportRepository>();
builder.Services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();

// Dependency Injection: Services (TV1)
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IEmailSenderService, EmailSenderService>();
builder.Services.AddHttpClient<IGoogleTokenValidator, GoogleTokenValidator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// Dependency Injection: Services (TV2)
builder.Services.AddScoped<IExamTextParserService, ExamTextParserService>();
builder.Services.AddScoped<IExamPdfGeneratorService, ExamPdfGeneratorService>();
builder.Services.AddScoped<IExamAuthoringService, ExamAuthoringService>();
builder.Services.AddScoped<IPrintTemplateService, PrintTemplateService>();
builder.Services.AddScoped<IShareService, ShareService>();

// Dependency Injection: Services (TV3 + Catalog)
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ILecturerDashboardService, LecturerDashboardService>();
builder.Services.AddScoped<IFolderService, FolderService>();
builder.Services.AddScoped<ILecturerExamService, LecturerExamService>();
builder.Services.AddScoped<IExamCollectionService, ExamCollectionService>();
builder.Services.AddScoped<ITrashService, TrashService>();
builder.Services.AddScoped<ILecturerErrorReportService, LecturerErrorReportService>();

// Dependency Injection: Student (TV4)
builder.Services.AddStudentServices();

// Dependency Injection: Services (TV5 - Admin)
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminCategoryService, AdminCategoryService>();
builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();
builder.Services.AddScoped<IAdminErrorReportService, AdminErrorReportService>();
builder.Services.AddScoped<IAdminAuditLogService, AdminAuditLogService>();

// Authentication (JWT Bearer + kiểm tra BR-04: tài khoản ACTIVE và khớp TokenVersion)
string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Chưa cấu hình Jwt:Key trong appsettings.json.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                string? tokenType = context.Principal?.FindFirst("token_type")?.Value;
                string? userIdText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                string? versionText = context.Principal?.FindFirst("token_version")?.Value;

                if (tokenType != "access"
                    || !long.TryParse(userIdText, out long userId)
                    || !int.TryParse(versionText, out int tokenVersion))
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                // BR-04: Thu hồi quyền ngay lập tức nếu tài khoản bị khóa hoặc vừa đổi mật khẩu/vai trò.
                IUserRepository userRepo = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                User? user = await userRepo.GetByIdReadOnlyAsync(userId, context.HttpContext.RequestAborted);
                if (user is null || user.Status != "ACTIVE" || user.TokenVersion != tokenVersion)
                {
                    context.Fail("Phiên đăng nhập đã hết hiệu lực hoặc tài khoản đang bị khóa.");
                }
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("StudentPdf", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var message = context.ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(error => !string.IsNullOrWhiteSpace(error))
                ?? "Dữ liệu đầu vào không hợp lệ.";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = message,
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["code"] = "VALIDATION_ERROR";
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem)
            {
                ContentTypes = { "application/problem+json" }
            };
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "ExamFlow API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập accessToken (không cần gõ chữ Bearer)."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseStatusCodePages(async statusContext =>
{
    var http = statusContext.HttpContext;
    var status = http.Response.StatusCode;
    if (status is not (401 or 403 or 404 or 429))
        return;

    var problem = new ProblemDetails
    {
        Status = status,
        Title = status switch
        {
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            _ => "Too Many Requests"
        },
        Instance = http.Request.Path
    };
    problem.Extensions["code"] = $"HTTP_{status}";
    problem.Extensions["traceId"] = http.TraceIdentifier;
    http.Response.ContentType = "application/problem+json";
    await http.Response.WriteAsync(JsonSerializer.Serialize(problem,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseStaticFiles();
app.UseRouting();
app.UseCors("AngularClient");
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

app.Run();
