using System.Text.Json;
using System.Text.RegularExpressions;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminUserService : IAdminUserService
{
    public const string SuperAdminEmail = "admin@examflow.vn";
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValidRoles = new(StringComparer.Ordinal) { "STUDENT", "LECTURER", "ADMIN" };

    private readonly IAdminUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IAdminUnitOfWork _unitOfWork;

    public AdminUserService(
        IAdminUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IAuditLogRepository auditLogRepository,
        IPasswordHasherService passwordHasher,
        IAdminUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _auditLogRepository = auditLogRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResultDto<AdminUserDto>> GetUsersAsync(
        AdminUserQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);
        var normalizedQuery = new AdminUserQueryDto
        {
            Role = query.Role,
            Status = query.Status,
            Q = query.Q,
            Page = page,
            PageSize = pageSize,
            Sort = query.Sort
        };

        var (items, totalItems) = await _userRepository.SearchAsync(normalizedQuery, cancellationToken);
        return PaginationHelper.CreateResult(items, page, pageSize, totalItems);
    }

    public async Task<AdminUserDto> CreateUserAsync(
        long actorId,
        string? ipAddress,
        AdminCreateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string fullName = (request.FullName ?? string.Empty).Trim();
        string email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        string role = (request.Role ?? string.Empty).Trim().ToUpperInvariant();
        string? phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        if (fullName.Length < 2 || fullName.Length > 150)
        {
            throw new AppException(400, "Họ và tên cần có từ 2 đến 150 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(email) || email.Length > 255 || !EmailRegex.IsMatch(email))
        {
            throw new AppException(400, "Email không đúng định dạng.");
        }

        ValidatePasswordStrength(request.Password);

        if (!ValidRoles.Contains(role))
        {
            throw new AppException(400, "Vai trò chỉ chấp nhận STUDENT, LECTURER hoặc ADMIN.");
        }

        if (await _userRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new AppException(409, "Email này đã được đăng ký trên hệ thống.");
        }

        DateTime nowUtc = DateTime.UtcNow;
        var user = new User
        {
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            FullName = fullName,
            Phone = phone,
            Role = role,
            Status = "ACTIVE",
            TokenVersion = 1,
            EmailVerifiedAt = nowUtc,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _userRepository.AddAsync(user, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "CREATE_USER",
                TargetType = "USER",
                TargetId = user.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    after = new { user.Email, user.FullName, user.Role, user.Status }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return MapToDto(user, null);
    }

    public async Task<AdminUserDto> UpdateUserAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        AdminUpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        User actor = await _userRepository.GetByIdReadOnlyAsync(actorId, cancellationToken)
            ?? throw new AppException(401, "Không xác định được tài khoản Quản trị viên đang thực hiện.");

        User user = await _userRepository.GetByIdForUpdateAsync(targetUserId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy người dùng.");

        bool actorIsSuperAdmin = IsSuperAdminEmail(actor.Email);
        if (request.Role is not null && user.Role == "ADMIN" && targetUserId != actorId && !actorIsSuperAdmin)
        {
            throw new AppException(403, "Chỉ tài khoản Admin tổng mới được chỉnh sửa quyền của tài khoản Admin khác.");
        }

        string requestedFullName = request.FullName is not null ? request.FullName.Trim() : user.FullName;
        string? requestedPhone = request.Phone is not null
            ? (string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim())
            : user.Phone;

        if (!actorIsSuperAdmin)
        {
            bool triesToEditName = request.FullName is not null
                && !string.Equals(requestedFullName, user.FullName, StringComparison.Ordinal);
            bool triesToEditPhone = request.Phone is not null
                && !string.Equals(requestedPhone, user.Phone, StringComparison.Ordinal);

            if (triesToEditName || triesToEditPhone)
            {
                throw new AppException(403, "Chỉ tài khoản Admin tổng (admin@examflow.vn) mới được phép sửa họ tên hoặc số điện thoại.");
            }
        }

        if (requestedFullName.Length < 2 || requestedFullName.Length > 150)
        {
            throw new AppException(400, "Họ và tên cần có từ 2 đến 150 ký tự.");
        }

        string nextRole = string.IsNullOrWhiteSpace(request.Role)
            ? user.Role
            : request.Role.Trim().ToUpperInvariant();

        if (!ValidRoles.Contains(nextRole))
        {
            throw new AppException(400, "Vai trò chỉ chấp nhận STUDENT, LECTURER hoặc ADMIN.");
        }

        bool roleChanged = !string.Equals(user.Role, nextRole, StringComparison.Ordinal);
        if (roleChanged)
        {
            if (targetUserId == actorId && nextRole != "ADMIN")
            {
                throw new AppException(422, "Không thể tự hạ vai trò Quản trị viên của chính bạn.");
            }

            if (IsSuperAdminEmail(user.Email) && !actorIsSuperAdmin)
            {
                throw new AppException(403, "Không thể thay đổi vai trò của tài khoản Admin tổng.");
            }

            if (user.Role == "ADMIN" && user.Status == "ACTIVE" && nextRole != "ADMIN")
            {
                int activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
                if (activeAdmins <= 1)
                {
                    throw new AppException(422, "Không thể gỡ quyền của Quản trị viên đang hoạt động cuối cùng.");
                }
            }
        }

        var before = new { user.FullName, user.Phone, user.Role, user.TokenVersion };
        DateTime nowUtc = DateTime.UtcNow;

        if (actorIsSuperAdmin)
        {
            user.FullName = requestedFullName;
            user.Phone = requestedPhone;
        }
        user.Role = nextRole;
        user.UpdatedAt = nowUtc;

        if (roleChanged)
        {
            // BR-03 / UC47: Đổi vai trò phải tăng token_version và thu hồi phiên để JWT cũ hết hiệu lực.
            user.TokenVersion += 1;
        }

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (roleChanged)
            {
                await _sessionRepository.RevokeAllByUserIdAsync(user.Id, nowUtc, ct);
            }

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "UPDATE_USER",
                TargetType = "USER",
                TargetId = user.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { user.FullName, user.Phone, user.Role, user.TokenVersion }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return MapToDto(user, null);
    }

    public async Task<AdminUserDto> UpdateUserStatusAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        AdminUpdateUserStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        User actor = await _userRepository.GetByIdReadOnlyAsync(actorId, cancellationToken)
            ?? throw new AppException(401, "Không xác định được tài khoản Quản trị viên đang thực hiện.");

        string nextStatus = (request.Status ?? string.Empty).Trim().ToUpperInvariant();
        if (nextStatus is not ("ACTIVE" or "LOCKED"))
        {
            throw new AppException(400, "Trạng thái chỉ chấp nhận ACTIVE hoặc LOCKED.");
        }

        string reason = (request.Reason ?? string.Empty).Trim();
        if (nextStatus == "LOCKED" && string.IsNullOrWhiteSpace(reason))
        {
            throw new AppException(400, "Vui lòng nhập lý do khóa tài khoản.");
        }

        User user = await _userRepository.GetByIdForUpdateAsync(targetUserId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy người dùng.");

        if (user.Role == "ADMIN" && targetUserId != actorId && !IsSuperAdminEmail(actor.Email))
        {
            throw new AppException(403, "Chỉ tài khoản Admin tổng mới được khóa hoặc mở khóa tài khoản Admin khác.");
        }

        if (targetUserId == actorId && nextStatus == "LOCKED")
        {
            throw new AppException(422, "Không thể tự khóa tài khoản của chính bạn.");
        }

        if (IsSuperAdminEmail(user.Email) && nextStatus == "LOCKED")
        {
            throw new AppException(422, "Không thể khóa tài khoản Admin tổng.");
        }

        bool isApproval = user.Status == "PENDING_EMAIL" && nextStatus == "ACTIVE";
        if (user.Status == "PENDING_EMAIL" && !isApproval)
        {
            throw new AppException(422, "Tài khoản chờ xác thực chỉ có thể được duyệt sang trạng thái hoạt động.");
        }

        if (user.Status == nextStatus)
        {
            throw new AppException(422, $"Tài khoản hiện đã ở trạng thái {nextStatus}.");
        }

        if (user.Role == "ADMIN" && nextStatus == "LOCKED" && user.Status == "ACTIVE")
        {
            int activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                throw new AppException(422, "Không thể khóa Quản trị viên đang hoạt động cuối cùng.");
            }
        }

        var before = new { user.Status, user.TokenVersion, user.EmailVerifiedAt };
        DateTime nowUtc = DateTime.UtcNow;

        user.Status = nextStatus;
        if (isApproval)
        {
            user.EmailVerifiedAt ??= nowUtc;
        }
        user.TokenVersion += 1;
        user.UpdatedAt = nowUtc;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (nextStatus == "LOCKED")
            {
                // BR-04: Thu hồi toàn bộ refresh session khi khóa tài khoản.
                await _sessionRepository.RevokeAllByUserIdAsync(user.Id, nowUtc, ct);
            }

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = isApproval ? "APPROVE_USER" : nextStatus == "LOCKED" ? "LOCK_USER" : "UNLOCK_USER",
                TargetType = "USER",
                TargetId = user.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { user.Status, user.TokenVersion, user.EmailVerifiedAt },
                    reason = string.IsNullOrWhiteSpace(reason) ? null : reason
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return MapToDto(user, nextStatus == "LOCKED" ? reason : null);
    }

    public async Task DeleteUserAsync(
        long actorId,
        string? ipAddress,
        long targetUserId,
        CancellationToken cancellationToken = default)
    {
        User actor = await _userRepository.GetByIdReadOnlyAsync(actorId, cancellationToken)
            ?? throw new AppException(401, "Không xác định được tài khoản Quản trị viên đang thực hiện.");

        if (targetUserId == actorId)
        {
            throw new AppException(422, "Không thể tự xóa tài khoản của chính bạn.");
        }

        User user = await _userRepository.GetByIdForUpdateAsync(targetUserId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy người dùng.");

        if (user.Role == "ADMIN" && !IsSuperAdminEmail(actor.Email))
        {
            throw new AppException(403, "Chỉ tài khoản Admin tổng mới được xóa tài khoản Admin khác.");
        }

        if (IsSuperAdminEmail(user.Email))
        {
            throw new AppException(422, "Không thể xóa tài khoản Admin tổng.");
        }

        if (user.Role == "ADMIN" && user.Status == "ACTIVE")
        {
            int activeAdmins = await _userRepository.CountActiveAdminsAsync(cancellationToken);
            if (activeAdmins <= 1)
            {
                throw new AppException(422, "Không thể xóa Quản trị viên đang hoạt động cuối cùng.");
            }
        }

        if (await _userRepository.HasBlockingReferencesAsync(targetUserId, cancellationToken))
        {
            throw new AppException(
                422,
                "Tài khoản đã phát sinh dữ liệu liên quan (đề thi, thư mục, lượt làm bài, báo cáo hoặc nhật ký), không thể xóa. Vui lòng sử dụng chức năng Khóa tài khoản.");
        }

        var snapshot = new { user.Email, user.FullName, user.Role, user.Status };
        DateTime nowUtc = DateTime.UtcNow;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            _userRepository.Remove(user);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = "DELETE_USER",
                TargetType = "USER",
                TargetId = targetUserId,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before = snapshot,
                    after = (object?)null
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);
    }

    private static bool IsSuperAdminEmail(string? email)
    {
        return string.Equals(email?.Trim(), SuperAdminEmail, StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidatePasswordStrength(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 100)
        {
            throw new AppException(400, "Mật khẩu phải có từ 8 đến 100 ký tự.");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new AppException(400, "Mật khẩu cần chứa ít nhất 1 chữ cái và 1 chữ số.");
        }
    }

    private static AdminUserDto MapToDto(User user, string? lockReason) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FullName = user.FullName,
        Phone = user.Phone,
        Role = user.Role,
        Status = user.Status,
        TokenVersion = user.TokenVersion,
        LockReason = lockReason,
        EmailVerifiedAt = user.EmailVerifiedAt,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
