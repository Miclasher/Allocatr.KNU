using SharedKernel;

namespace Domain.Users;

public sealed record SupervisorRoleRequestSubmittedDomainEvent(Guid RequestId) : IDomainEvent;
