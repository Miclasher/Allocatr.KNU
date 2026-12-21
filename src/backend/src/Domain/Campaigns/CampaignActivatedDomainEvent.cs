using SharedKernel;

namespace Domain.Campaigns;

public sealed record CampaignActivatedDomainEvent(Guid CampaignId) : IDomainEvent;
