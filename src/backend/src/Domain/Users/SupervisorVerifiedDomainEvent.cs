using SharedKernel;

namespace Domain.Users;

public sealed record SupervisorVerifiedDomainEvent(Guid SupervisorId, Guid UserId) : IDomainEvent;
