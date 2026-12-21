using SharedKernel;

namespace Domain.Documents;

public sealed record DocumentGeneratedDomainEvent(Guid DocumentId) : IDomainEvent;
