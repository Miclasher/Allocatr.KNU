using SharedKernel;

namespace Domain.Topics;

public static class TopicErrors
{
    public static readonly Error NewVersionNotAllowed = Error.Conflict(
        "Topics.NewVersionNotAllowed",
        "A new version can be proposed only after a revision request or a rejection");

    public static readonly Error WrongPreviousVersion = Error.Conflict(
        "Topics.WrongPreviousVersion",
        "The previous version belongs to another assignment");

    public static readonly Error NotUnderReview = Error.Conflict(
        "Topics.NotUnderReview",
        "The topic has already been reviewed");

    public static Error NotFound(Guid topicId) => Error.NotFound(
        "Topics.NotFound",
        $"The topic with the Id = '{topicId}' was not found");
}
