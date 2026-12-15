using System.Reflection;
using System.Text.Json;
using ExamFlow.API.Controllers;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Repositories;
using ExamFlow.Infrastructure.Implement.Services;
using Microsoft.AspNetCore.Authorization;

namespace ExamFlow.Tests;

public class AdminServiceTests
{
    private readonly InMemoryAdminUnitOfWork _uow = new();
    private readonly InMemoryAuditLogRepo _auditRepo = new();
    private readonly InMemoryNotificationRepo _notificationRepo = new();
    private readonly InMemorySessionRepo _sessionRepo = new();
    private readonly InMemoryAdminUserRepo _userRepo = new();
    private readonly InMemoryCategoryRepo _categoryRepo = new();
    private readonly InMemoryModerationRepo _moderationRepo = new();
    private readonly InMemoryErrorReportRepo _reportRepo = new();
    private readonly PasswordHasherService _passwordHasher = new();

    [Fact]
    public void All_Admin_Controllers_Require_ADMIN_Role()
    {
        Type[] adminControllers =
        {
            typeof(AdminDashboardController),
            typeof(AdminUsersController),
            typeof(AdminCategoriesController),
            typeof(AdminModerationController),
            typeof(AdminErrorReportsController),
            typeof(AdminAuditLogsController)
        };

        foreach (Type controller in adminControllers)
        {
            AuthorizeAttribute? attr = controller.GetCustomAttribute<AuthorizeAttribute>(inherit: true);
            Assert.NotNull(attr);
            Assert.Equal("ADMIN", attr!.Roles);
        }
    }

    [Fact]
    public async Task CreateSubject_And_Hide_Enforces_Duplicates_And_Writes_AuditLogs()
    {
        var service = new AdminCategoryService(_categoryRepo, _auditRepo, _uow);

        AdminSubjectDto created = await service.CreateSubjectAsync(5, "127.0.0.1", new AdminCreateSubjectRequestDto
        {
            Code = "bio",
            Name = "Sinh học"
        });

        Assert.True(created.Id > 0);
        Assert.Equal("BIO", created.Code);
        Assert.False(created.IsHidden);
        Assert.Single(_auditRepo.Logs);
        Assert.Equal("CREATE_SUBJECT", _auditRepo.Logs[0].Action);
        Assert.Equal(created.Id, _auditRepo.Logs[0].TargetId);

        AppException dupEx = await Assert.ThrowsAsync<AppException>(() =>
            service.CreateSubjectAsync(5, "127.0.0.1", new AdminCreateSubjectRequestDto
            {
                Code = "BIO2",
                Name = "Sinh học"
            }));
        Assert.Equal(409, dupEx.StatusCode);

        AdminSubjectDto hidden = await service.UpdateSubjectAsync(5, "127.0.0.1", created.Id, new AdminUpdateSubjectRequestDto
        {
            IsHidden = true
        });
        Assert.True(hidden.IsHidden);
        Assert.Equal("HIDE_SUBJECT", _auditRepo.Logs[1].Action);
    }

    [Fact]
    public async Task UpdateUser_RoleChange_Increments_TokenVersion_And_Revokes_Sessions()
    {
        User lecturer = _userRepo.Seed(new User
        {
            Id = 10,
            Email = "lec@examflow.edu.vn",
            FullName = "Lecturer A",
            Role = "LECTURER",
            Status = "ACTIVE",
            TokenVersion = 1
        });
        _sessionRepo.SeedActiveSession(lecturer.Id);

        var service = new AdminUserService(_userRepo, _sessionRepo, _auditRepo, _passwordHasher, _uow);
        AdminUserDto updated = await service.UpdateUserAsync(5, "10.0.0.1", lecturer.Id, new AdminUpdateUserRequestDto
        {
            FullName = "Lecturer A Updated",
            Role = "ADMIN"
        });

        Assert.Equal("ADMIN", updated.Role);
        Assert.Equal(2, updated.TokenVersion);
        Assert.True(_sessionRepo.AllRevokedFor(lecturer.Id));
        Assert.Single(_auditRepo.Logs);
        Assert.Equal("UPDATE_USER", _auditRepo.Logs[0].Action);
    }

    [Fact]
    public async Task LockUser_Revokes_Sessions_And_Blocks_SelfLock_And_LastAdminLock()
    {
        User onlyAdmin = _userRepo.Seed(new User
        {
            Id = 5,
            Email = "admin@examflow.edu.vn",
            FullName = "Admin One",
            Role = "ADMIN",
            Status = "ACTIVE",
            TokenVersion = 1
        });
        User student = _userRepo.Seed(new User
        {
            Id = 11,
            Email = "sv@examflow.edu.vn",
            FullName = "Student B",
            Role = "STUDENT",
            Status = "ACTIVE",
            TokenVersion = 1
        });
        _sessionRepo.SeedActiveSession(student.Id);

        var service = new AdminUserService(_userRepo, _sessionRepo, _auditRepo, _passwordHasher, _uow);

        // Cannot lock self
        AppException selfEx = await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateUserStatusAsync(onlyAdmin.Id, "127.0.0.1", onlyAdmin.Id, new AdminUpdateUserStatusRequestDto
            {
                Status = "LOCKED",
                Reason = "test"
            }));
        Assert.Equal(422, selfEx.StatusCode);

        // Cannot lock last active admin even by another actor
        AppException lastAdminEx = await Assert.ThrowsAsync<AppException>(() =>
            service.UpdateUserStatusAsync(999, "127.0.0.1", onlyAdmin.Id, new AdminUpdateUserStatusRequestDto
            {
                Status = "LOCKED",
                Reason = "test"
            }));
        Assert.Equal(422, lastAdminEx.StatusCode);

        // Locking student revokes sessions and records reason in audit log
        AdminUserDto locked = await service.UpdateUserStatusAsync(onlyAdmin.Id, "127.0.0.1", student.Id, new AdminUpdateUserStatusRequestDto
        {
            Status = "LOCKED",
            Reason = "Spam vi phạm"
        });

        Assert.Equal("LOCKED", locked.Status);
        Assert.Equal(2, locked.TokenVersion);
        Assert.Equal("Spam vi phạm", locked.LockReason);
        Assert.True(_sessionRepo.AllRevokedFor(student.Id));
        Assert.Equal("LOCK_USER", _auditRepo.Logs[0].Action);
        using JsonDocument doc = JsonDocument.Parse(_auditRepo.Logs[0].DetailsJson!);
        Assert.Equal("Spam vi phạm", doc.RootElement.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task ModerateExam_Hides_Exam_Notifies_Lecturer_And_Writes_AuditLog()
    {
        _moderationRepo.Seed(new Exam
        {
            Id = 42,
            OwnerId = 2,
            Title = "Đề vi phạm bản quyền",
            Visibility = "PUBLIC",
            AnswerVisibility = "WITH_ANSWERS",
            MaterialType = "PRACTICE_TEST",
            QuestionCount = 10,
            IsModeratedHidden = false,
            Owner = new User { Id = 2, FullName = "GV Hương", Email = "huong@examflow.edu.vn", Role = "LECTURER", Status = "ACTIVE" }
        });

        var service = new AdminModerationService(_moderationRepo, _notificationRepo, _auditRepo, _uow);

        AppException missingReason = await Assert.ThrowsAsync<AppException>(() =>
            service.ModerateExamAsync(5, "127.0.0.1", 42, new AdminModerateExamRequestDto
            {
                IsModeratedHidden = true,
                ModerationReason = "   "
            }));
        Assert.Equal(400, missingReason.StatusCode);

        AdminPublicExamDto result = await service.ModerateExamAsync(5, "127.0.0.1", 42, new AdminModerateExamRequestDto
        {
            IsModeratedHidden = true,
            ModerationReason = "Không rõ nguồn bản quyền"
        });

        Assert.True(result.IsModeratedHidden);
        Assert.Equal("Không rõ nguồn bản quyền", result.ModerationReason);
        Assert.Single(_notificationRepo.Items);
        Assert.Equal(2, _notificationRepo.Items[0].UserId);
        Assert.Equal("EXAM_MODERATION", _notificationRepo.Items[0].Type);
        Assert.Single(_auditRepo.Logs);
        Assert.Equal("HIDE_PUBLIC_EXAM", _auditRepo.Logs[0].Action);
    }

    [Fact]
    public async Task ResolveReport_Enforces_Admin_Scope_And_Notifies_Reporter()
    {
        _reportRepo.Seed(new ExamErrorReport
        {
            Id = 1,
            ReporterId = 3,
            ReportScope = "EXAM_CONTENT",
            Category = "WRONG_ANSWER",
            Description = "Câu 1 sai đáp án",
            Status = "PENDING"
        });
        _reportRepo.Seed(new ExamErrorReport
        {
            Id = 2,
            ReporterId = 4,
            ExamId = 6,
            ReportScope = AdminErrorReportRepository.ScopeViolationOrSystem,
            Category = "POLICY_VIOLATION",
            Description = "Quảng cáo trái phép",
            Status = "PENDING"
        });

        var service = new AdminErrorReportService(_reportRepo, _notificationRepo, _auditRepo, _uow);

        // Lecturer-scoped report cannot be resolved by Admin endpoint
        AppException wrongScope = await Assert.ThrowsAsync<AppException>(() =>
            service.ResolveReportAsync(5, "127.0.0.1", 1, new AdminResolveErrorReportRequestDto
            {
                Status = "RESOLVED",
                HandlerNote = "Handled"
            }));
        Assert.Equal(404, wrongScope.StatusCode);

        AdminErrorReportDto resolved = await service.ResolveReportAsync(5, "127.0.0.1", 2, new AdminResolveErrorReportRequestDto
        {
            Status = "RESOLVED",
            HandlerNote = "Đã gỡ đề vi phạm."
        });

        Assert.Equal("RESOLVED", resolved.Status);
        Assert.Equal("Đã gỡ đề vi phạm.", resolved.HandlerNote);
        Assert.Single(_notificationRepo.Items);
        Assert.Equal(4, _notificationRepo.Items[0].UserId);
        Assert.Equal("EXAM_ERROR_RESOLVED", _notificationRepo.Items[0].Type);
        Assert.Single(_auditRepo.Logs);
        Assert.Equal("RESOLVE_REPORT", _auditRepo.Logs[0].Action);
    }

    [Fact]
    public async Task Transaction_Rolls_Back_When_AuditLog_Fails()
    {
        _reportRepo.Seed(new ExamErrorReport
        {
            Id = 7,
            ReporterId = 4,
            ReportScope = AdminErrorReportRepository.ScopeViolationOrSystem,
            Category = "SYSTEM_BUG",
            Description = "Lỗi tải PDF",
            Status = "PENDING"
        });
        _auditRepo.ThrowOnAdd = true;

        var service = new AdminErrorReportService(_reportRepo, _notificationRepo, _auditRepo, _uow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ResolveReportAsync(5, "127.0.0.1", 7, new AdminResolveErrorReportRequestDto
            {
                Status = "RESOLVED",
                HandlerNote = "Đã sửa"
            }));

        Assert.True(_uow.RolledBack);
    }

    private sealed class InMemoryAdminUnitOfWork : IAdminUnitOfWork
    {
        public bool RolledBack { get; private set; }

        public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        {
            try
            {
                await operation(cancellationToken);
            }
            catch
            {
                RolledBack = true;
                throw;
            }
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryAuditLogRepo : IAuditLogRepository
    {
        public List<AuditLog> Logs { get; } = new();
        public bool ThrowOnAdd { get; set; }
        private long _nextId = 1;

        public Task<(List<AdminAuditLogDto> Items, int TotalItems, AdminAuditLogMetaDto Meta)> SearchAsync(
            AdminAuditLogQueryDto query,
            CancellationToken cancellationToken = default)
        {
            var items = Logs.Select(l => new AdminAuditLogDto
            {
                Id = l.Id,
                ActorId = l.ActorId,
                ActorName = "Admin",
                Action = l.Action,
                TargetType = l.TargetType,
                TargetId = l.TargetId,
                DetailsJson = l.DetailsJson,
                IpAddress = l.IpAddress,
                CreatedAt = l.CreatedAt
            }).ToList();
            return Task.FromResult((items, items.Count, new AdminAuditLogMetaDto()));
        }

        public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
        {
            if (ThrowOnAdd)
            {
                throw new InvalidOperationException("Simulated audit failure");
            }
            if (auditLog.Id == 0) auditLog.Id = _nextId++;
            Logs.Add(auditLog);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryNotificationRepo : INotificationRepository
    {
        public List<Notification> Items { get; } = new();
        private long _nextId = 1;

        public Task<(List<Notification> Items, int TotalItems, int UnreadCount)> GetByUserIdAsync(
            long userId, bool? isRead, int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult((Items, Items.Count, Items.Count(n => !n.IsRead)));

        public Task<Notification?> GetByIdForUserAsync(long id, long userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(n => n.Id == id && n.UserId == userId));

        public Task<int> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Count(n => n.UserId == userId && !n.IsRead));

        public Task MarkAllReadAsync(long userId, DateTime readAtUtc, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Remove(Notification notification) => Items.Remove(notification);

        public Task<int> DeleteReadByUserAsync(long userId, CancellationToken cancellationToken = default)
        {
            int removed = Items.RemoveAll(n => n.UserId == userId && n.IsRead);
            return Task.FromResult(removed);
        }

        public Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            if (notification.Id == 0) notification.Id = _nextId++;
            Items.Add(notification);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemorySessionRepo : IUserSessionRepository
    {
        private readonly List<UserSession> _sessions = new();

        public void SeedActiveSession(long userId)
        {
            _sessions.Add(new UserSession
            {
                Id = _sessions.Count + 1,
                UserId = userId,
                RefreshTokenHash = $"hash_{userId}_{_sessions.Count}",
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            });
        }

        public bool AllRevokedFor(long userId) =>
            _sessions.Where(s => s.UserId == userId).All(s => s.RevokedAt != null);

        public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult(_sessions.FirstOrDefault(s => s.RefreshTokenHash == refreshTokenHash));

        public Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
        {
            _sessions.Add(session);
            return Task.CompletedTask;
        }

        public Task RevokeAllByUserIdAsync(long userId, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
        {
            foreach (UserSession s in _sessions.Where(s => s.UserId == userId && s.RevokedAt == null))
            {
                s.RevokedAt = revokedAtUtc;
            }
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryAdminUserRepo : IAdminUserRepository
    {
        private readonly List<User> _users = new();
        private long _nextId = 100;

        public User Seed(User user)
        {
            _users.Add(user);
            return user;
        }

        public Task<(List<AdminUserDto> Items, int TotalItems)> SearchAsync(AdminUserQueryDto query, CancellationToken cancellationToken = default) =>
            Task.FromResult((_users.Select(u => new AdminUserDto
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Role = u.Role,
                Status = u.Status,
                TokenVersion = u.TokenVersion
            }).ToList(), _users.Count));

        public Task<User?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));

        public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.Count(u => u.Role == "ADMIN" && u.Status == "ACTIVE"));

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            if (user.Id == 0) user.Id = _nextId++;
            _users.Add(user);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryCategoryRepo : IAdminCategoryRepository
    {
        private readonly List<Subject> _subjects = new();
        private readonly List<GradeLevel> _grades = new();
        private long _nextSubjectId = 1;
        private long _nextGradeId = 1;

        public Task<List<AdminSubjectDto>> GetSubjectsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default) =>
            Task.FromResult(_subjects.Select(s => new AdminSubjectDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                IsHidden = s.IsHidden
            }).ToList());

        public Task<Subject?> GetSubjectByIdAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_subjects.FirstOrDefault(s => s.Id == id));

        public Task<bool> SubjectNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_subjects.Any(s => string.Equals(s.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) && (!excludeId.HasValue || s.Id != excludeId.Value)));

        public Task<bool> SubjectCodeExistsAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_subjects.Any(s => s.Code != null && string.Equals(s.Code, code.Trim(), StringComparison.OrdinalIgnoreCase) && (!excludeId.HasValue || s.Id != excludeId.Value)));

        public Task AddSubjectAsync(Subject subject, CancellationToken cancellationToken = default)
        {
            if (subject.Id == 0) subject.Id = _nextSubjectId++;
            _subjects.Add(subject);
            return Task.CompletedTask;
        }

        public Task<(int FolderCount, int CollectionCount)> GetSubjectUsageAsync(long subjectId, CancellationToken cancellationToken = default) =>
            Task.FromResult((0, 0));

        public Task<List<AdminGradeLevelDto>> GetGradeLevelsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default) =>
            Task.FromResult(_grades.Select(g => new AdminGradeLevelDto
            {
                Id = g.Id,
                Name = g.Name,
                SortOrder = g.SortOrder,
                IsHidden = g.IsHidden
            }).ToList());

        public Task<GradeLevel?> GetGradeLevelByIdAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_grades.FirstOrDefault(g => g.Id == id));

        public Task<bool> GradeLevelNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_grades.Any(g => string.Equals(g.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) && (!excludeId.HasValue || g.Id != excludeId.Value)));

        public Task<int> GetMaxGradeLevelSortOrderAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_grades.Count == 0 ? 0 : _grades.Max(g => g.SortOrder));

        public Task AddGradeLevelAsync(GradeLevel gradeLevel, CancellationToken cancellationToken = default)
        {
            if (gradeLevel.Id == 0) gradeLevel.Id = _nextGradeId++;
            _grades.Add(gradeLevel);
            return Task.CompletedTask;
        }

        public Task<(int FolderCount, int CollectionCount)> GetGradeLevelUsageAsync(long gradeLevelId, CancellationToken cancellationToken = default) =>
            Task.FromResult((0, 0));

        public Task<CatalogMetadataDto> GetVisibleCatalogMetadataAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogMetadataDto());
    }

    private sealed class InMemoryModerationRepo : IAdminModerationRepository
    {
        private readonly List<Exam> _exams = new();

        public void Seed(Exam exam) => _exams.Add(exam);

        public Task<(List<AdminPublicExamDto> Items, int TotalItems)> SearchPublicExamsAsync(AdminModerationQueryDto query, CancellationToken cancellationToken = default) =>
            Task.FromResult((new List<AdminPublicExamDto>(), 0));

        public Task<Exam?> GetPublicExamForModerationAsync(long examId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_exams.FirstOrDefault(e => e.Id == examId && e.Visibility == "PUBLIC" && e.DeletedAt == null));

        public Task<AdminPublicExamDto?> GetPublicExamDtoByIdAsync(long examId, CancellationToken cancellationToken = default)
        {
            Exam? e = _exams.FirstOrDefault(x => x.Id == examId);
            if (e is null) return Task.FromResult<AdminPublicExamDto?>(null);
            return Task.FromResult<AdminPublicExamDto?>(new AdminPublicExamDto
            {
                Id = e.Id,
                Title = e.Title,
                LecturerId = e.OwnerId,
                LecturerName = e.Owner?.FullName ?? string.Empty,
                IsModeratedHidden = e.IsModeratedHidden,
                ModerationReason = e.ModerationReason,
                ModeratedBy = e.ModeratedBy,
                ModeratedAt = e.ModeratedAt
            });
        }
    }

    private sealed class InMemoryErrorReportRepo : IAdminErrorReportRepository
    {
        private readonly List<ExamErrorReport> _reports = new();

        public void Seed(ExamErrorReport report) => _reports.Add(report);

        public Task<(List<AdminErrorReportDto> Items, int TotalItems)> SearchAdminReportsAsync(AdminErrorReportQueryDto query, CancellationToken cancellationToken = default) =>
            Task.FromResult((new List<AdminErrorReportDto>(), 0));

        public Task<ExamErrorReport?> GetAdminReportByIdAsync(long reportId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_reports.FirstOrDefault(r =>
                r.Id == reportId && r.ReportScope == AdminErrorReportRepository.ScopeViolationOrSystem));

        public Task<AdminErrorReportDto?> GetAdminReportDtoByIdAsync(long reportId, CancellationToken cancellationToken = default)
        {
            ExamErrorReport? r = _reports.FirstOrDefault(x =>
                x.Id == reportId && x.ReportScope == AdminErrorReportRepository.ScopeViolationOrSystem);
            if (r is null) return Task.FromResult<AdminErrorReportDto?>(null);
            return Task.FromResult<AdminErrorReportDto?>(new AdminErrorReportDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReportScope = r.ReportScope,
                Category = r.Category,
                Description = r.Description,
                Status = r.Status,
                HandlerId = r.HandlerId,
                HandlerNote = r.HandlerNote,
                ResolvedAt = r.ResolvedAt
            });
        }
    }
}
