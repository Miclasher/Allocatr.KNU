using SharedKernel;

namespace Domain.Allocation;

public sealed record PreferenceListWithdrawnDomainEvent(Guid PreferenceListId) : IDomainEvent;
