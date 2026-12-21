namespace Domain.Users;

public sealed class AdminProfile : Profile
{
    private AdminProfile(
        Guid userId,
        IReadOnlyCollection<Permission> permissions,
        Guid? scopeUnitId,
        DateTime utcNow)
        : base(userId, RoleType.Admin, utcNow)
    {
        Permissions = [.. permissions.Distinct()];
        ScopeUnitId = scopeUnitId;
    }

    // For EF Core
    private AdminProfile()
    {
    }

    public Permission[] Permissions { get; private set; }

    /// <summary>The faculty or department the admin manages; null means the whole system.</summary>
    public Guid? ScopeUnitId { get; private set; }

    public static AdminProfile Create(
        Guid userId,
        IReadOnlyCollection<Permission> permissions,
        Guid? scopeUnitId,
        DateTime utcNow) =>
        new(userId, permissions, scopeUnitId, utcNow);

    public bool Can(Permission permission) => IsActive && Permissions.Contains(permission);
}
