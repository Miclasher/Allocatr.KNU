using SharedKernel;

namespace Domain.Allocation;

public sealed record InvitationAcceptedDomainEvent(Guid InvitationId) : IDomainEvent;
