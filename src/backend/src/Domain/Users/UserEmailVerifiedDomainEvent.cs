using SharedKernel;

namespace Domain.Users;

public sealed record UserEmailVerifiedDomainEvent(Guid UserId) : IDomainEvent;
