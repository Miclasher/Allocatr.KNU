using SharedKernel;

namespace Domain.Users;

public sealed record UserOnboardingCompletedDomainEvent(Guid UserId) : IDomainEvent;
