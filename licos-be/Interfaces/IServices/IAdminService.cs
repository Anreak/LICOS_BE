using licos_be.DTOs.Admin;
using Microsoft.AspNetCore.Http;

namespace licos_be.Interfaces.IServices;

public interface IAdminService
{
    /// <summary>Whitelist a batch of emails – creates ACTIVE users with MEMBER role.</summary>
    Task<AdminWhitelistResultDto> AddWhitelistAsync(WhitelistEmailsDto dto);

    /// <summary>Return paged list of PENDING users.</summary>
    Task<AdminPagedResultDto<AdminPendingUserDto>> GetPendingUsersAsync(int page, int pageSize);

    /// <summary>Aggregate dashboard statistics.</summary>
    Task<AdminDashboardStatsResponseDto> GetDashboardStatsAsync(CancellationToken cancellationToken);

    /// <summary>Approve a pending user (set status ACTIVE + audit).</summary>
    Task ApproveUserAsync(Guid userId, Guid adminId);

    /// <summary>Reject a pending user (set status REJECTED + audit).</summary>
    Task RejectUserAsync(Guid userId, Guid adminId);

    /// <summary>Query approval / rejection audit history.</summary>
    Task<AdminPagedResultDto<AdminApprovalHistoryItemDto>> GetApprovalHistoryAsync(
        string? email, DateTime? dateFrom, DateTime? dateTo, string? action, int page, int pageSize);

    /// <summary>Query all users with filters.</summary>
    Task<AdminPagedResultDto<AdminUserDto>> GetAllUsersAsync(
        int page, int pageSize, string? search, DateTime? dateFrom, DateTime? dateTo, string? role, string? status);

    /// <summary>Set user status with admin-safety guard.</summary>
    Task SetUserStatusAsync(Guid userId, string newStatus);

    /// <summary>Set user roles with admin-safety guard.</summary>
    Task<List<string>> SetUserRolesAsync(Guid userId, List<string> roles);

    /// <summary>Import users from an uploaded CSV / XLSX file.</summary>
    Task<AdminImportResultDto> ImportUsersAsync(IFormFile file, string? defaultRole);
}
