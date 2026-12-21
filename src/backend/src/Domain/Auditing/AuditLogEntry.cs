using Domain.Users;
using SharedKernel;

namespace Domain.Auditing;

/// <summary>
/// An append-only record of a change, so it has no methods that modify it. <see cref="EntityType"/> and
/// <see cref="EntityId"/> aren't a foreign key: the log outlives the entities it describes.
/// </summary>
public sealed class AuditLogEntry : Entity<Guid>
{
    private readonly List<AuditFieldChange> _changes = [];

    public AuditLogEntry(IEnumerable<AuditFieldChange> changes)
        : base(Guid.CreateVersion7())
    {
        _changes.AddRange(changes);
    }

    // For EF Core
    private AuditLogEntry()
    {
    }

    public required DateTime OccurredAt { get; init; }

    /// <summary>Who performed the action; null means the system.</summary>
    public Guid? ActorId { get; init; }
    public RoleType? ActorRole { get; init; }

    /// <summary>On whose behalf the action was performed, if the actor impersonated someone.</summary>
    public Guid? ImpersonatedUserId { get; init; }
    public Guid? CampaignId { get; init; }
    public Guid? UnitId { get; init; }
    public required AuditAction Action { get; init; }
    public required string EntityType { get; init; }
    public Guid? EntityId { get; init; }
    public required AuditOutcome Outcome { get; init; }
    public required AuditSeverity Severity { get; init; }
    public required string Message { get; init; }
    public string? FailureReason { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? RequestId { get; init; }
    public string? CorrelationId { get; init; }
    public IReadOnlyCollection<AuditFieldChange> Changes => _changes.AsReadOnly();
}
