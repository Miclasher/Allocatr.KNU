using SharedKernel;

namespace Domain.Users;

public sealed record StudentGpaChangedDomainEvent(Guid StudentId) : IDomainEvent;
