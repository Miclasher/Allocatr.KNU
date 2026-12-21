using SharedKernel;

namespace Domain.Users;

public sealed record SupervisorVerificationRevokedDomainEvent(Guid SupervisorId, Guid UserId) : IDomainEvent;
