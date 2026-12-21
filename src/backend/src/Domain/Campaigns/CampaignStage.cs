using SharedKernel;

namespace Domain.Campaigns;

public sealed class CampaignStage : Entity<Guid>
{
    internal CampaignStage(Guid campaignId, StageSchedule schedule, int orderIndex)
        : base(Guid.CreateVersion7())
    {
        CampaignId = campaignId;
        Type = schedule.Type;
        OrderIndex = orderIndex;
        StartsAt = schedule.StartsAt;
        EndsAt = schedule.EndsAt;
        Status = StageStatus.Planned;
    }

    // For EF Core
    private CampaignStage()
    {
    }

    public Guid CampaignId { get; private set; }
    public StageType Type { get; private set; }
    public int OrderIndex { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public StageStatus Status { get; private set; }

    /// <summary>
    /// An administrator opens a stage, possibly before <see cref="StartsAt"/>, so only the deadline is compared with the time.
    /// </summary>
    public bool IsOpen(DateTime at) => Status == StageStatus.Open && at < EndsAt;

    internal void Open() => Status = StageStatus.Open;

    internal void Close() => Status = StageStatus.Closed;
}
