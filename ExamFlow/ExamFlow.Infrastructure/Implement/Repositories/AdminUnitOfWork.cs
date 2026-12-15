using ExamFlow.Application.Common;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminUnitOfWork : IAdminUnitOfWork
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminUnitOfWork(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await operation(cancellationToken);
            await SaveChangesWithConflictMappingAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return SaveChangesWithConflictMappingAsync(cancellationToken);
    }

    private async Task SaveChangesWithConflictMappingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number is 2601 or 2627)
        {
            throw new AppException(409, ResolveUniqueConflictMessage(sqlEx.Message));
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number == 547)
        {
            throw new AppException(422, "Không thể xóa hoặc sửa dữ liệu đang được bản ghi khác tham chiếu.");
        }
    }

    private static string ResolveUniqueConflictMessage(string sqlMessage)
    {
        if (sqlMessage.Contains("UQ_users_email", StringComparison.OrdinalIgnoreCase))
        {
            return "Email này đã được đăng ký trên hệ thống.";
        }

        if (sqlMessage.Contains("UQ_subjects_name", StringComparison.OrdinalIgnoreCase))
        {
            return "Tên môn học này đã tồn tại.";
        }

        if (sqlMessage.Contains("UQ_subjects_code", StringComparison.OrdinalIgnoreCase))
        {
            return "Mã môn học này đã tồn tại.";
        }

        if (sqlMessage.Contains("UQ_grade_levels_name", StringComparison.OrdinalIgnoreCase))
        {
            return "Tên lớp/khối lớp này đã tồn tại.";
        }

        return "Dữ liệu bị trùng với bản ghi đã tồn tại.";
    }
}
