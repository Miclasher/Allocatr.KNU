using SharedKernel;

namespace Domain.Users;

public sealed record SupervisorRoleRequestApprovedDomainEvent(Guid RequestId) : IDomainEvent;
