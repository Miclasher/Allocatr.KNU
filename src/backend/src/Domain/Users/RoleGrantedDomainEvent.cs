using SharedKernel;

namespace Domain.Users;

public sealed record RoleGrantedDomainEvent(Guid UserId, RoleType Role) : IDomainEvent;
