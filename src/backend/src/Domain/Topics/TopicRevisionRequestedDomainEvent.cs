using SharedKernel;

namespace Domain.Topics;

public sealed record TopicRevisionRequestedDomainEvent(Guid TopicId) : IDomainEvent;
