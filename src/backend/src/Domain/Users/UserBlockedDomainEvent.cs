using SharedKernel;

namespace Domain.Users;

public sealed record UserBlockedDomainEvent(Guid UserId) : IDomainEvent;
