using SharedKernel;

namespace Domain.Documents;

public static class DocumentErrors
{
    public static readonly Error TopicNotApproved = Error.Conflict(
        "Documents.TopicNotApproved",
        "A document can be generated only for an approved topic");

    public static Error NotFound(Guid documentId) => Error.NotFound(
        "Documents.NotFound",
        $"The document with the Id = '{documentId}' was not found");
}
