using SharedKernel;

namespace Domain.Campaigns;

/// <summary>
/// A supervisor's slots in a campaign. <see cref="FilledSlots"/> is stored, so two students accepted at the same time
/// conflict on this row instead of both taking the last slot.
/// </summary>
public sealed class SupervisorQuota : Entity<Guid>
{
    private SupervisorQuota(Guid campaignId, Guid supervisorId, int slots, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        CampaignId = campaignId;
        SupervisorId = supervisorId;
        RequestedSlots = slots;
        ApprovedSlots = slots;
        UpdatedAt = utcNow;
    }

    // For EF Core
    private SupervisorQuota()
    {
    }

    public Guid CampaignId { get; private set; }
    public Guid SupervisorId { get; private set; }
    public int RequestedSlots { get; private set; }
    public int ApprovedSlots { get; private set; }

    /// <summary>The number of the supervisor's active assignments in the campaign.</summary>
    public int FilledSlots { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static SupervisorQuota Create(Guid campaignId, Guid supervisorId, int slots, DateTime utcNow) =>
        new(campaignId, supervisorId, slots, utcNow);

    public int FreeSlots() => ApprovedSlots - FilledSlots;

    public bool HasPendingChange() => RequestedSlots != ApprovedSlots;

    /// <summary>Asks for a different number of slots. It takes effect after <see cref="Approve"/>.</summary>
    public Result RequestSlots(int slots, DateTime utcNow)
    {
        if (slots < FilledSlots)
        {
            return QuotaErrors.BelowFilledSlots;
        }

        RequestedSlots = slots;
        UpdatedAt = utcNow;
        Raise(new QuotaChangeRequestedDomainEvent(Id));

        return new Success();
    }

    /// <summary>Sets the number of slots and resolves a pending request, whatever number it asked for.</summary>
    public Result Approve(int slots, DateTime utcNow)
    {
        if (slots < FilledSlots)
        {
            return QuotaErrors.BelowFilledSlots;
        }

        RequestedSlots = slots;
        ApprovedSlots = slots;
        UpdatedAt = utcNow;
        Raise(new QuotaApprovedDomainEvent(Id));

        return new Success();
    }

    internal Result OccupySlot(Guid campaignId, Guid supervisorId)
    {
        if (!BelongsTo(campaignId, supervisorId))
        {
            return QuotaErrors.WrongQuota;
        }

        if (FreeSlots() <= 0)
        {
            return QuotaErrors.NoFreeSlots;
        }

        FilledSlots++;

        return new Success();
    }

    internal Result ReleaseSlot(Guid campaignId, Guid supervisorId)
    {
        if (!BelongsTo(campaignId, supervisorId))
        {
            return QuotaErrors.WrongQuota;
        }

        FilledSlots--;

        return new Success();
    }

    private bool BelongsTo(Guid campaignId, Guid supervisorId) =>
        CampaignId == campaignId && SupervisorId == supervisorId;
}
