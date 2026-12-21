using SharedKernel;

namespace Domain.Allocation;

public sealed record ApplicationAcceptedDomainEvent(Guid PreferenceItemId) : IDomainEvent;
