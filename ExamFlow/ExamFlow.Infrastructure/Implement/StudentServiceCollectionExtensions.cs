using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class StudentServiceCollectionExtensions
{
    public static IServiceCollection AddStudentServices(this IServiceCollection services)
    {
        services.AddScoped<IStudentLibraryRepository, StudentLibraryRepository>();
        services.AddScoped<IStudentBookmarksRepository, StudentBookmarksRepository>();
        services.AddScoped<IStudentErrorReportsRepository, StudentErrorReportsRepository>();
        services.AddScoped<IStudentInsightsRepository, StudentInsightsRepository>();
        services.AddScoped<IStudentExamActionRepository, StudentExamActionRepository>();

        services.AddScoped<IStudentLibraryService, StudentLibraryService>();
        services.AddScoped<IStudentBookmarksService, StudentBookmarksService>();
        services.AddScoped<IStudentErrorReportsService, StudentErrorReportsService>();
        services.AddScoped<IStudentInsightsService, StudentInsightsService>();
        services.AddScoped<IStudentPdfService, StudentPdfService>();
        services.AddScoped<IStudentExamActionService, StudentExamActionService>();

        return services;
    }
}
