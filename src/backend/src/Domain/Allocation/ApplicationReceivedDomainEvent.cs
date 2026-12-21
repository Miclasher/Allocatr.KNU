using SharedKernel;

namespace Domain.Allocation;

public sealed record ApplicationReceivedDomainEvent(Guid PreferenceItemId) : IDomainEvent;
