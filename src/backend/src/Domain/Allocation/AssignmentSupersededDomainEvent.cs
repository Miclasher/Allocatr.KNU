using SharedKernel;

namespace Domain.Allocation;

public sealed record AssignmentSupersededDomainEvent(Guid AssignmentId) : IDomainEvent;
