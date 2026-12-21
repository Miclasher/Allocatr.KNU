using Domain.Research;

namespace Domain.UnitTests.Research;

public sealed class ResearchInterestTests
{
    [Fact]
    public void Create_Should_LinkToParent()
    {
        var parent = ResearchInterest.Create("AI");

        var child = ResearchInterest.Create("NLP", "Natural language processing", parent.Id);

        parent.ParentId.ShouldBeNull();
        child.ParentId.ShouldBe(parent.Id);
        child.Description.ShouldBe("Natural language processing");
        child.Embedding.ShouldBeNull();
    }

    [Fact]
    public void SetEmbedding_Should_StoreVector()
    {
        var interest = ResearchInterest.Create("AI");

        interest.SetEmbedding([0.5f, 1f]);

        interest.Embedding.ShouldBe([0.5f, 1f]);
    }
}
