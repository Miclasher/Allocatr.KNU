using SharedKernel;

namespace Domain.Campaigns;

public sealed record CampaignCreatedDomainEvent(Guid CampaignId) : IDomainEvent;
