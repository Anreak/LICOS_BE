namespace licos_be.DTOs.Admin;

// ───────── Generic paged result ─────────
public sealed class AdminPagedResultDto<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
    public int CurrentPage { get; init; }
    public int PageSize { get; init; }
}

// ───────── Whitelist ─────────
public sealed class AdminWhitelistResultDto
{
    public int TotalInput { get; init; }
    public int CreatedCount { get; init; }
    public List<string> CreatedEmails { get; init; } = [];
    public int ExistedCount { get; init; }
    public List<AdminExistedEmailDto> Existed { get; init; } = [];
}

public sealed class AdminExistedEmailDto
{
    public string Email { get; init; } = "";
    public string Status { get; init; } = "";
}

// ───────── Pending users ─────────
public sealed class AdminPendingUserDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = "";
    public string? FullName { get; init; }
    public string? GoogleSub { get; init; }
    public DateTime CreatedAt { get; init; }
}

// ───────── Approval history ─────────
public sealed class AdminApprovalHistoryItemDto
{
    public Guid UserAccessAuditId { get; init; }
    public string UserEmail { get; init; } = "";
    public string Action { get; init; } = "";
    public DateTime ActionAt { get; init; }
    public DateTime UserCreatedAt { get; init; }
    public string ActionByAdminEmail { get; init; } = "";
}

// ───────── All users ─────────
public sealed class AdminUserDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = "";
    public string? FullName { get; init; }
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public List<string> Roles { get; init; } = [];
}

// ───────── Import result ─────────
public sealed class AdminImportResultDto
{
    public int TotalRows { get; init; }
    public int Created { get; init; }
    public int Updated { get; init; }
}
