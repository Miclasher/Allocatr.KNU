using SharedKernel;

namespace Domain.Users;

public sealed record SupervisorRoleRequestRejectedDomainEvent(Guid RequestId) : IDomainEvent;
