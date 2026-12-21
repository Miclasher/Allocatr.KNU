using SharedKernel;

namespace Domain.Campaigns;

public sealed record QuotaChangeRequestedDomainEvent(Guid QuotaId) : IDomainEvent;
