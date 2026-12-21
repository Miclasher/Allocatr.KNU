using SharedKernel;

namespace Domain.Allocation;

public sealed record InvitationDeclinedDomainEvent(Guid InvitationId) : IDomainEvent;
