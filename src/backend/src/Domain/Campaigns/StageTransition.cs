namespace Domain.Campaigns;

public sealed record StageTransition(IReadOnlyList<StageType> Closed, StageType Opened);
