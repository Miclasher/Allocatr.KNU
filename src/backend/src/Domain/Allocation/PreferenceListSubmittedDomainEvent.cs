using SharedKernel;

namespace Domain.Allocation;

public sealed record PreferenceListSubmittedDomainEvent(Guid PreferenceListId) : IDomainEvent;
