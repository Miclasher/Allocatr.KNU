using SharedKernel;

namespace Domain.Users;

public sealed record RoleRevokedDomainEvent(Guid UserId, RoleType Role) : IDomainEvent;
