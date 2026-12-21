using SharedKernel;

namespace Domain.Users;

/// <summary>A user's role. Each user has at most one profile per role.</summary>
public abstract class Profile : Entity<Guid>
{
    protected Profile(Guid userId, RoleType role, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        UserId = userId;
        Role = role;
        IsActive = true;
        GrantedAt = utcNow;
    }

    // For EF Core
    protected Profile()
    {
    }

    public Guid UserId { get; private set; }
    public RoleType Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime GrantedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public Result Activate(DateTime utcNow)
    {
        if (IsActive)
        {
            return ProfileErrors.AlreadyActive;
        }

        IsActive = true;
        GrantedAt = utcNow;
        RevokedAt = null;
        Raise(new RoleGrantedDomainEvent(UserId, Role));

        return new Success();
    }

    public Result Revoke(DateTime utcNow)
    {
        if (!IsActive)
        {
            return ProfileErrors.AlreadyRevoked;
        }

        IsActive = false;
        RevokedAt = utcNow;
        Raise(new RoleRevokedDomainEvent(UserId, Role));

        return new Success();
    }
}
