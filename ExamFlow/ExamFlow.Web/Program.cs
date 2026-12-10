using ExamFlow.Web.Services.Implementations;
using ExamFlow.Web.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

var backendBaseUrl = builder.Configuration["BackendApi:BaseUrl"] ?? "https://localhost:7001";

// 1. Service riêng cho Xác thực (Login, Register, Refresh Token, Logout)
builder.Services.AddHttpClient<IAuthApiService, AuthApiService>(client =>
{
    client.BaseAddress = new Uri(backendBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 2. Client dùng chung cho tất cả các API nghiệp vụ khác
builder.Services.AddHttpClient<IApiClientService, ApiClientService>(client =>
{
    client.BaseAddress = new Uri(backendBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<ITokenCookieService, TokenCookieService>();
builder.Services.AddScoped<IProfileNotificationApiService, ProfileNotificationApiService>();
builder.Services.AddScoped<IPublicCatalogApiService, PublicCatalogApiService>();
builder.Services.AddScoped<ILecturerApiService, LecturerApiService>();
builder.Services.AddScoped<IStudentApiService, StudentApiService>();
builder.Services.AddScoped<IAdminApiService, AdminApiService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
