using SharedKernel;

namespace Domain.Allocation;

public sealed record ApplicationRejectedDomainEvent(Guid PreferenceItemId) : IDomainEvent;
