using SharedKernel;

namespace Domain.Campaigns;

public sealed record QuotaApprovedDomainEvent(Guid QuotaId) : IDomainEvent;
