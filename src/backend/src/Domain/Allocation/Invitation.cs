using Domain.Campaigns;
using Domain.Users;
using SharedKernel;

namespace Domain.Allocation;

public sealed class Invitation : Entity<Guid>
{
    private Invitation(Guid campaignId, Guid supervisorId, InvitationDraft draft, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        CampaignId = campaignId;
        SupervisorId = supervisorId;
        StudentId = draft.StudentId;
        Message = draft.Message;
        Status = InvitationStatus.Pending;
        SentAt = utcNow;
        ExpiresAt = draft.ExpiresAt;
    }

    // For EF Core
    private Invitation()
    {
    }

    public Guid CampaignId { get; private set; }
    public Guid SupervisorId { get; private set; }
    public Guid StudentId { get; private set; }
    public string Message { get; private set; }

    /// <summary>The stored status. Use <see cref="StatusAt"/> to take the expiry into account.</summary>
    public InvitationStatus Status { get; private set; }
    public DateTime SentAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public string? DeclineReason { get; private set; }

    /// <param name="campaign">The campaign, with its stages loaded.</param>
    /// <param name="supervisor">The inviting supervisor.</param>
    /// <param name="draft">The student, the message and the expiry.</param>
    /// <param name="usedInvitations">The supervisor's invitations in the campaign that aren't revoked.</param>
    /// <param name="studentAssigned">Whether the student already has an active assignment in the campaign.</param>
    /// <param name="utcNow">The current time.</param>
    public static Result<Invitation> Send(
        AllocationCampaign campaign,
        SupervisorProfile supervisor,
        InvitationDraft draft,
        int usedInvitations,
        bool studentAssigned,
        DateTime utcNow)
    {
        if (campaign.EnsureStageOpen(StageType.DirectInvites, utcNow) is Failure(var error))
        {
            return error;
        }

        if (!supervisor.IsVerified())
        {
            return ProfileErrors.NotVerified;
        }

        if (usedInvitations >= campaign.InviteLimitPerSupervisor)
        {
            return InvitationErrors.LimitReached;
        }

        if (studentAssigned)
        {
            return InvitationErrors.StudentAlreadyAssigned;
        }

        DateTime stageEndsAt = campaign.Stages.Single(stage => stage.Type == StageType.DirectInvites).EndsAt;

        if (draft.ExpiresAt <= utcNow || draft.ExpiresAt > stageEndsAt)
        {
            return InvitationErrors.InvalidExpiry;
        }

        var invitation = new Invitation(campaign.Id, supervisor.Id, draft, utcNow);
        invitation.Raise(new InvitationSentDomainEvent(invitation.Id));

        return invitation;
    }

    public InvitationStatus StatusAt(DateTime at) =>
        Status == InvitationStatus.Pending && at >= ExpiresAt ? InvitationStatus.Expired : Status;

    /// <summary>Assigns the student to the supervisor, takes a slot and locks the student's preference list.</summary>
    /// <param name="quota">The inviting supervisor's quota in the campaign.</param>
    /// <param name="preferences">The student's preference list in the campaign, if there is one.</param>
    /// <param name="studentAssigned">Whether the student already has an active assignment in the campaign.</param>
    /// <param name="utcNow">The current time.</param>
    public Result<Assignment> Accept(
        SupervisorQuota quota,
        PreferenceList? preferences,
        bool studentAssigned,
        DateTime utcNow)
    {
        if (EnsurePending(utcNow) is Failure(var error))
        {
            return error;
        }

        if (studentAssigned)
        {
            return InvitationErrors.StudentAlreadyAssigned;
        }

        if (preferences is not null &&
            (preferences.CampaignId != CampaignId || preferences.StudentId != StudentId))
        {
            return PreferenceErrors.WrongList;
        }

        if (quota.OccupySlot(CampaignId, SupervisorId) is Failure(var quotaError))
        {
            return quotaError;
        }

        Status = InvitationStatus.Accepted;
        RespondedAt = utcNow;
        preferences?.Lock(utcNow);
        Raise(new InvitationAcceptedDomainEvent(Id));

        return Assignment.FromInvitation(this, utcNow);
    }

    public Result Decline(string? reason, DateTime utcNow)
    {
        if (EnsurePending(utcNow) is Failure(var error))
        {
            return error;
        }

        Status = InvitationStatus.Declined;
        RespondedAt = utcNow;
        DeclineReason = reason;
        Raise(new InvitationDeclinedDomainEvent(Id));

        return new Success();
    }

    public Result Revoke(DateTime utcNow)
    {
        if (EnsurePending(utcNow) is Failure(var error))
        {
            return error;
        }

        Status = InvitationStatus.Revoked;
        Raise(new InvitationRevokedDomainEvent(Id));

        return new Success();
    }

    private Result EnsurePending(DateTime utcNow) => StatusAt(utcNow) switch
    {
        InvitationStatus.Pending => new Success(),
        InvitationStatus.Expired => InvitationErrors.Expired,
        _ => InvitationErrors.NotPending
    };
}
