using SharedKernel;

namespace Domain.Topics;

public sealed record TopicRejectedDomainEvent(Guid TopicId) : IDomainEvent;
