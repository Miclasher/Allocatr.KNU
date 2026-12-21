using SharedKernel;

namespace Domain.Campaigns;

public sealed record CampaignStageChangedDomainEvent(Guid CampaignId, IReadOnlyList<StageType> Closed, StageType Opened) : IDomainEvent;
