using Domain.Campaigns;
using Domain.Users;
using SharedKernel;

namespace Domain.Allocation;

public sealed class Assignment : Entity<Guid>
{
    private Assignment(Guid campaignId, Guid studentId, Guid supervisorId, AssignmentSource source, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        CampaignId = campaignId;
        StudentId = studentId;
        SupervisorId = supervisorId;
        Source = source;
        Status = AssignmentStatus.Active;
        AssignedAt = utcNow;
        Raise(new AssignmentCreatedDomainEvent(Id));
    }

    // For EF Core
    private Assignment()
    {
    }

    public Guid CampaignId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid SupervisorId { get; private set; }
    public AssignmentSource Source { get; private set; }
    public AssignmentStatus Status { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public int? MatchedPreferenceRank { get; private set; }
    public Guid? InvitationId { get; private set; }
    public Guid? PreferenceItemId { get; private set; }

    /// <summary>The <c>AdminProfile</c> that made a manual correction.</summary>
    public Guid? CorrectedById { get; private set; }
    public string? CorrectionReason { get; private set; }

    /// <summary>The earlier assignment that this one replaces.</summary>
    public Guid? ReplacesId { get; private set; }

    /// <param name="studentId">The student to assign.</param>
    /// <param name="quota">The new supervisor's quota in the campaign.</param>
    /// <param name="admin">The administrator who makes the correction.</param>
    /// <param name="reason">Why the correction is needed.</param>
    /// <param name="utcNow">The current time.</param>
    public static Result<Assignment> CreateManual(
        Guid studentId,
        SupervisorQuota quota,
        AdminProfile admin,
        string reason,
        DateTime utcNow)
    {
        if (!admin.Can(Permission.CorrectAllocation))
        {
            return ProfileErrors.PermissionRequired(Permission.CorrectAllocation);
        }

        if (quota.OccupySlot(quota.CampaignId, quota.SupervisorId) is Failure(var error))
        {
            return error;
        }

        return new Assignment(quota.CampaignId, studentId, quota.SupervisorId, AssignmentSource.Manual, utcNow)
        {
            CorrectedById = admin.Id,
            CorrectionReason = reason
        };
    }

    /// <summary>Replaces this assignment with <paramref name="by"/> and frees the slot it took.</summary>
    /// <param name="by">The new assignment of the same student in the same campaign.</param>
    /// <param name="quota">The quota of this assignment's supervisor.</param>
    public Result Supersede(Assignment by, SupervisorQuota quota)
    {
        if (Status != AssignmentStatus.Active)
        {
            return AssignmentErrors.NotActive;
        }

        if (by.Id == Id ||
            by.Status != AssignmentStatus.Active ||
            by.CampaignId != CampaignId ||
            by.StudentId != StudentId)
        {
            return AssignmentErrors.InvalidReplacement;
        }

        if (quota.ReleaseSlot(CampaignId, SupervisorId) is Failure(var error))
        {
            return error;
        }

        Status = AssignmentStatus.Superseded;
        by.ReplacesId = Id;
        Raise(new AssignmentSupersededDomainEvent(Id));

        return new Success();
    }

    internal static Assignment FromInvitation(Invitation invitation, DateTime utcNow) =>
        new(
            invitation.CampaignId,
            invitation.StudentId,
            invitation.SupervisorId,
            AssignmentSource.Invitation,
            utcNow)
        {
            InvitationId = invitation.Id
        };

    internal static Assignment FromApplication(PreferenceList list, PreferenceItem item, DateTime utcNow) =>
        new(list.CampaignId, list.StudentId, item.SupervisorId, AssignmentSource.Application, utcNow)
        {
            PreferenceItemId = item.Id,
            MatchedPreferenceRank = item.Rank
        };
}
