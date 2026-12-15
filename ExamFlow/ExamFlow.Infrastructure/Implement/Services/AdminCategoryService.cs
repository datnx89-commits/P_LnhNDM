using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminCategoryService : IAdminCategoryService
{
    private readonly IAdminCategoryRepository _categoryRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAdminUnitOfWork _unitOfWork;

    public AdminCategoryService(
        IAdminCategoryRepository categoryRepository,
        IAuditLogRepository auditLogRepository,
        IAdminUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public Task<List<AdminSubjectDto>> GetSubjectsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default)
    {
        return _categoryRepository.GetSubjectsAsync(q, isHidden, cancellationToken);
    }

    public async Task<AdminSubjectDto> CreateSubjectAsync(
        long actorId,
        string? ipAddress,
        AdminCreateSubjectRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 150)
        {
            throw new AppException(400, "Tên môn học không được để trống và tối đa 150 ký tự.");
        }

        string? code = NormalizeCode(request.Code);

        if (await _categoryRepository.SubjectNameExistsAsync(name, null, cancellationToken))
        {
            throw new AppException(409, "Tên môn học này đã tồn tại.");
        }

        if (code is not null && await _categoryRepository.SubjectCodeExistsAsync(code, null, cancellationToken))
        {
            throw new AppException(409, "Mã môn học này đã tồn tại.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        var subject = new Subject
        {
            Code = code,
            Name = name,
            IsHidden = false,
            CreatedBy = actorId,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _categoryRepository.AddSubjectAsync(subject, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "CREATE_SUBJECT",
                TargetType = "SUBJECT",
                TargetId = subject.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    after = new { subject.Code, subject.Name, subject.IsHidden }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return MapSubject(subject, 0, 0);
    }

    public async Task<AdminSubjectDto> UpdateSubjectAsync(
        long actorId,
        string? ipAddress,
        long subjectId,
        AdminUpdateSubjectRequestDto request,
        CancellationToken cancellationToken = default)
    {
        Subject subject = await _categoryRepository.GetSubjectByIdAsync(subjectId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy môn học.");

        string nextName = request.Name is not null ? request.Name.Trim() : subject.Name;
        if (string.IsNullOrWhiteSpace(nextName) || nextName.Length > 150)
        {
            throw new AppException(400, "Tên môn học không được để trống và tối đa 150 ký tự.");
        }

        string? nextCode = request.ClearCode
            ? null
            : (request.Code is not null ? NormalizeCode(request.Code) : subject.Code);

        if (!string.Equals(subject.Name, nextName, StringComparison.OrdinalIgnoreCase)
            && await _categoryRepository.SubjectNameExistsAsync(nextName, subjectId, cancellationToken))
        {
            throw new AppException(409, "Tên môn học này đã tồn tại.");
        }

        if (nextCode is not null
            && !string.Equals(subject.Code, nextCode, StringComparison.OrdinalIgnoreCase)
            && await _categoryRepository.SubjectCodeExistsAsync(nextCode, subjectId, cancellationToken))
        {
            throw new AppException(409, "Mã môn học này đã tồn tại.");
        }

        bool nextHidden = request.IsHidden ?? subject.IsHidden;
        var before = new { subject.Code, subject.Name, subject.IsHidden };
        string action = nextHidden != subject.IsHidden
            ? (nextHidden ? "HIDE_SUBJECT" : "SHOW_SUBJECT")
            : "UPDATE_SUBJECT";

        DateTime nowUtc = DateTime.UtcNow;
        subject.Code = nextCode;
        subject.Name = nextName;
        subject.IsHidden = nextHidden;
        subject.UpdatedAt = nowUtc;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = action,
                TargetType = "SUBJECT",
                TargetId = subject.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { subject.Code, subject.Name, subject.IsHidden }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        (int folderCount, int collectionCount) = await _categoryRepository.GetSubjectUsageAsync(subjectId, cancellationToken);
        return MapSubject(subject, folderCount, collectionCount);
    }

    public Task<List<AdminGradeLevelDto>> GetGradeLevelsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default)
    {
        return _categoryRepository.GetGradeLevelsAsync(q, isHidden, cancellationToken);
    }

    public async Task<AdminGradeLevelDto> CreateGradeLevelAsync(
        long actorId,
        string? ipAddress,
        AdminCreateGradeLevelRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            throw new AppException(400, "Tên lớp/khối lớp không được để trống và tối đa 100 ký tự.");
        }

        if (await _categoryRepository.GradeLevelNameExistsAsync(name, null, cancellationToken))
        {
            throw new AppException(409, "Tên lớp/khối lớp này đã tồn tại.");
        }

        int sortOrder = request.SortOrder ?? (await _categoryRepository.GetMaxGradeLevelSortOrderAsync(cancellationToken) + 1);
        if (sortOrder < 0)
        {
            throw new AppException(400, "Thứ tự sắp xếp không được âm.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        var gradeLevel = new GradeLevel
        {
            Name = name,
            SortOrder = sortOrder,
            IsHidden = false,
            CreatedBy = actorId,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _categoryRepository.AddGradeLevelAsync(gradeLevel, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "CREATE_GRADE_LEVEL",
                TargetType = "GRADE_LEVEL",
                TargetId = gradeLevel.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    after = new { gradeLevel.Name, gradeLevel.SortOrder, gradeLevel.IsHidden }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return MapGradeLevel(gradeLevel, 0, 0);
    }

    public async Task<AdminGradeLevelDto> UpdateGradeLevelAsync(
        long actorId,
        string? ipAddress,
        long gradeLevelId,
        AdminUpdateGradeLevelRequestDto request,
        CancellationToken cancellationToken = default)
    {
        GradeLevel gradeLevel = await _categoryRepository.GetGradeLevelByIdAsync(gradeLevelId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy lớp/khối lớp.");

        string nextName = request.Name is not null ? request.Name.Trim() : gradeLevel.Name;
        if (string.IsNullOrWhiteSpace(nextName) || nextName.Length > 100)
        {
            throw new AppException(400, "Tên lớp/khối lớp không được để trống và tối đa 100 ký tự.");
        }

        if (!string.Equals(gradeLevel.Name, nextName, StringComparison.OrdinalIgnoreCase)
            && await _categoryRepository.GradeLevelNameExistsAsync(nextName, gradeLevelId, cancellationToken))
        {
            throw new AppException(409, "Tên lớp/khối lớp này đã tồn tại.");
        }

        int nextSortOrder = request.SortOrder ?? gradeLevel.SortOrder;
        if (nextSortOrder < 0)
        {
            throw new AppException(400, "Thứ tự sắp xếp không được âm.");
        }

        bool nextHidden = request.IsHidden ?? gradeLevel.IsHidden;
        var before = new { gradeLevel.Name, gradeLevel.SortOrder, gradeLevel.IsHidden };
        string action = nextHidden != gradeLevel.IsHidden
            ? (nextHidden ? "HIDE_GRADE_LEVEL" : "SHOW_GRADE_LEVEL")
            : "UPDATE_GRADE_LEVEL";

        DateTime nowUtc = DateTime.UtcNow;
        gradeLevel.Name = nextName;
        gradeLevel.SortOrder = nextSortOrder;
        gradeLevel.IsHidden = nextHidden;
        gradeLevel.UpdatedAt = nowUtc;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = action,
                TargetType = "GRADE_LEVEL",
                TargetId = gradeLevel.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { gradeLevel.Name, gradeLevel.SortOrder, gradeLevel.IsHidden }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        (int folderCount, int collectionCount) = await _categoryRepository.GetGradeLevelUsageAsync(gradeLevelId, cancellationToken);
        return MapGradeLevel(gradeLevel, folderCount, collectionCount);
    }

    public async Task<AdminConvertedCategoryDto> ConvertCategoryAsync(
        long actorId,
        string? ipAddress,
        AdminConvertCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string sourceType = NormalizeCategoryType(request.SourceType);
        string targetType = NormalizeCategoryType(request.TargetType);

        if (sourceType == targetType)
        {
            if (targetType == "SUBJECT")
            {
                AdminSubjectDto updated = await UpdateSubjectAsync(actorId, ipAddress, request.SourceId, new AdminUpdateSubjectRequestDto
                {
                    Name = request.Name,
                    Code = request.Code,
                    ClearCode = string.IsNullOrWhiteSpace(request.Code)
                }, cancellationToken);
                return new AdminConvertedCategoryDto { CategoryType = "SUBJECT", Subject = updated };
            }

            AdminGradeLevelDto updatedGrade = await UpdateGradeLevelAsync(actorId, ipAddress, request.SourceId, new AdminUpdateGradeLevelRequestDto
            {
                Name = request.Name,
                SortOrder = request.SortOrder
            }, cancellationToken);
            return new AdminConvertedCategoryDto { CategoryType = "GRADE", GradeLevel = updatedGrade };
        }

        string name = (request.Name ?? string.Empty).Trim();
        DateTime nowUtc = DateTime.UtcNow;

        if (sourceType == "SUBJECT")
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                throw new AppException(400, "Tên lớp/khối lớp không được để trống và tối đa 100 ký tự.");
            }

            Subject source = await _categoryRepository.GetSubjectByIdAsync(request.SourceId, cancellationToken)
                ?? throw new AppException(404, "Không tìm thấy môn học.");

            (int folderCount, int collectionCount) = await _categoryRepository.GetSubjectUsageAsync(source.Id, cancellationToken);
            if (folderCount > 0 || collectionCount > 0)
            {
                throw new AppException(422, "Danh mục đã có thư mục hoặc bộ đề gắn vào, không thể chuyển loại (BR-17).");
            }

            if (await _categoryRepository.GradeLevelNameExistsAsync(name, null, cancellationToken))
            {
                throw new AppException(409, "Tên lớp/khối lớp này đã tồn tại.");
            }

            int sortOrder = request.SortOrder ?? (await _categoryRepository.GetMaxGradeLevelSortOrderAsync(cancellationToken) + 1);
            if (sortOrder < 0)
            {
                throw new AppException(400, "Thứ tự sắp xếp không được âm.");
            }

            var target = new GradeLevel
            {
                Name = name,
                SortOrder = sortOrder,
                IsHidden = source.IsHidden,
                CreatedBy = actorId,
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            var before = new { CategoryType = "SUBJECT", source.Id, source.Code, source.Name, source.IsHidden };

            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                _categoryRepository.RemoveSubject(source);
                await _categoryRepository.AddGradeLevelAsync(target, ct);
                await _unitOfWork.SaveChangesAsync(ct);

                await _auditLogRepository.AddAsync(new AuditLog
                {
                    ActorId = actorId,
                    Action = "CONVERT_CATEGORY",
                    TargetType = "GRADE_LEVEL",
                    TargetId = target.Id,
                    DetailsJson = JsonSerializer.Serialize(new
                    {
                        before,
                        after = new { CategoryType = "GRADE", target.Id, target.Name, target.SortOrder, target.IsHidden }
                    }),
                    IpAddress = ipAddress,
                    CreatedAt = nowUtc
                }, ct);
            }, cancellationToken);

            return new AdminConvertedCategoryDto
            {
                CategoryType = "GRADE",
                GradeLevel = MapGradeLevel(target, 0, 0)
            };
        }

        // GRADE -> SUBJECT
        if (string.IsNullOrWhiteSpace(name) || name.Length > 150)
        {
            throw new AppException(400, "Tên môn học không được để trống và tối đa 150 ký tự.");
        }

        GradeLevel sourceGrade = await _categoryRepository.GetGradeLevelByIdAsync(request.SourceId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy lớp/khối lớp.");

        (int gradeFolders, int gradeCollections) = await _categoryRepository.GetGradeLevelUsageAsync(sourceGrade.Id, cancellationToken);
        if (gradeFolders > 0 || gradeCollections > 0)
        {
            throw new AppException(422, "Danh mục đã có thư mục hoặc bộ đề gắn vào, không thể chuyển loại (BR-17).");
        }

        string? code = NormalizeCode(request.Code);
        if (await _categoryRepository.SubjectNameExistsAsync(name, null, cancellationToken))
        {
            throw new AppException(409, "Tên môn học này đã tồn tại.");
        }

        if (code is not null && await _categoryRepository.SubjectCodeExistsAsync(code, null, cancellationToken))
        {
            throw new AppException(409, "Mã môn học này đã tồn tại.");
        }

        var targetSubject = new Subject
        {
            Code = code,
            Name = name,
            IsHidden = sourceGrade.IsHidden,
            CreatedBy = actorId,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        var beforeGrade = new { CategoryType = "GRADE", sourceGrade.Id, sourceGrade.Name, sourceGrade.SortOrder, sourceGrade.IsHidden };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            _categoryRepository.RemoveGradeLevel(sourceGrade);
            await _categoryRepository.AddSubjectAsync(targetSubject, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "CONVERT_CATEGORY",
                TargetType = "SUBJECT",
                TargetId = targetSubject.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before = beforeGrade,
                    after = new { CategoryType = "SUBJECT", targetSubject.Id, targetSubject.Code, targetSubject.Name, targetSubject.IsHidden }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return new AdminConvertedCategoryDto
        {
            CategoryType = "SUBJECT",
            Subject = MapSubject(targetSubject, 0, 0)
        };
    }

    private static string NormalizeCategoryType(string? rawType)
    {
        string normalized = (rawType ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized is not ("SUBJECT" or "GRADE"))
        {
            throw new AppException(400, "Loại danh mục chỉ chấp nhận SUBJECT hoặc GRADE.");
        }

        return normalized;
    }

    private static string? NormalizeCode(string? rawCode)
    {
        if (string.IsNullOrWhiteSpace(rawCode))
        {
            return null;
        }

        string code = rawCode.Trim().ToUpperInvariant();
        if (code.Length > 50)
        {
            throw new AppException(400, "Mã môn học tối đa 50 ký tự.");
        }

        return code;
    }

    private static AdminSubjectDto MapSubject(Subject s, int folderCount, int collectionCount) => new()
    {
        Id = s.Id,
        Code = s.Code,
        Name = s.Name,
        IsHidden = s.IsHidden,
        FolderCount = folderCount,
        CollectionCount = collectionCount,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };

    private static AdminGradeLevelDto MapGradeLevel(GradeLevel g, int folderCount, int collectionCount) => new()
    {
        Id = g.Id,
        Name = g.Name,
        SortOrder = g.SortOrder,
        IsHidden = g.IsHidden,
        FolderCount = folderCount,
        CollectionCount = collectionCount,
        CreatedAt = g.CreatedAt,
        UpdatedAt = g.UpdatedAt
    };
}
