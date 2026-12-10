using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ExamFlowDbContext>(options => options.UseSqlServer(connectionString));

// Dependency Injection: Repositories
builder.Services.AddScoped<ICatalogRepository, CatalogRepository>();
builder.Services.AddScoped<IStudentLibraryRepository, StudentLibraryRepository>();
builder.Services.AddScoped<IStudentBookmarkRepository, StudentBookmarkRepository>();
builder.Services.AddScoped<IStudentErrorReportRepository, StudentErrorReportRepository>();

// Dependency Injection: Services
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IStudentLibraryService, StudentLibraryService>();
builder.Services.AddScoped<IStudentBookmarkService, StudentBookmarkService>();
builder.Services.AddScoped<IStudentErrorReportService, StudentErrorReportService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AngularClient");
app.UseAuthorization();
app.MapControllers();

app.Run();
