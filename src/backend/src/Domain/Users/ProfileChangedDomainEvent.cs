using SharedKernel;

namespace Domain.Users;

public sealed record ProfileChangedDomainEvent(Guid ProfileId) : IDomainEvent;
