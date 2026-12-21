using Domain.Documents;
using Domain.Topics;

namespace Domain.UnitTests.Documents;

public sealed class GeneratedDocumentTests
{
    private readonly DocumentTemplate _template =
        DocumentTemplate.Create(Guid.NewGuid(), DocumentType.TopicApplication, "Заява", 1, "body");

    private readonly TopicProposal _topic = TopicProposal.Propose(
        TestData.Assignment(),
        null,
        Guid.NewGuid(),
        new TopicContent("Тема", "Topic", "Анотація"),
        TestData.Now).Get();

    [Fact]
    public void Create_Should_CreateUnsignedDocument_WhenTopicIsApproved()
    {
        _topic.Approve(null, TestData.Now).ShouldSucceed();

        GeneratedDocument document = Create().Get();

        document.ShouldSatisfyAllConditions(
            () => document.AssignmentId.ShouldBe(_topic.AssignmentId),
            () => document.TopicId.ShouldBe(_topic.Id),
            () => document.TemplateId.ShouldBe(_template.Id),
            () => document.Type.ShouldBe(DocumentType.TopicApplication),
            () => document.Format.ShouldBe(FileFormat.Pdf),
            () => document.FileUri.ShouldBe("documents/1.pdf"),
            () => document.SignatureStatus.ShouldBe(SignatureStatus.NotSigned),
            () => document.DomainEvents.ShouldBe([new DocumentGeneratedDomainEvent(document.Id)]));
    }

    [Fact]
    public void Create_Should_Fail_WhenTopicIsNotApproved()
    {
        Create().ShouldFailWith(DocumentErrors.TopicNotApproved);
    }

    private Result<GeneratedDocument> Create() =>
        GeneratedDocument.Create(_template, _topic, FileFormat.Pdf, "documents/1.pdf", "checksum", TestData.Now);
}
