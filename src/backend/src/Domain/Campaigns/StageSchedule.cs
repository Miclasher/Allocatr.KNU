namespace Domain.Campaigns;

public sealed record StageSchedule(StageType Type, DateTime StartsAt, DateTime EndsAt);
