using Domain.Allocation;
using Domain.Campaigns;

namespace Domain.UnitTests.Campaigns;

public sealed class SupervisorQuotaTests
{
    [Fact]
    public void Create_Should_ApproveInitialSlots()
    {
        SupervisorQuota quota = TestData.Quota(5);

        quota.ApprovedSlots.ShouldBe(5);
        quota.FilledSlots.ShouldBe(0);
        quota.FreeSlots().ShouldBe(5);
        quota.HasPendingChange().ShouldBeFalse();
    }

    [Fact]
    public void RequestSlots_Should_LeaveApprovedSlotsUnchanged()
    {
        SupervisorQuota quota = TestData.Quota(5);

        quota.RequestSlots(8, TestData.Now).ShouldSucceed();

        quota.RequestedSlots.ShouldBe(8);
        quota.ApprovedSlots.ShouldBe(5);
        quota.HasPendingChange().ShouldBeTrue();
        quota.DomainEvents.ShouldBe([new QuotaChangeRequestedDomainEvent(quota.Id)]);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(6)]
    public void Approve_Should_ResolvePendingChange(int approved)
    {
        SupervisorQuota quota = TestData.Quota(5);
        quota.RequestSlots(8, TestData.Now).ShouldSucceed();

        quota.Approve(approved, TestData.Now).ShouldSucceed();

        quota.ApprovedSlots.ShouldBe(approved);
        quota.HasPendingChange().ShouldBeFalse();
        quota.DomainEvents.ShouldContain(new QuotaApprovedDomainEvent(quota.Id));
    }

    [Fact]
    public void Slots_Should_NotDropBelowFilledSlots()
    {
        SupervisorQuota quota = TestData.Quota(3);
        Fill(quota);
        Fill(quota);

        quota.RequestSlots(1, TestData.Now).ShouldFailWith(QuotaErrors.BelowFilledSlots);
        quota.Approve(1, TestData.Now).ShouldFailWith(QuotaErrors.BelowFilledSlots);
        quota.RequestSlots(2, TestData.Now).ShouldSucceed();
        quota.Approve(2, TestData.Now).ShouldSucceed();

        quota.FreeSlots().ShouldBe(0);
    }

    [Fact]
    public void AcceptedStudents_Should_FillSlotsUpToTheLimit()
    {
        SupervisorQuota quota = TestData.Quota(2);

        Fill(quota);
        quota.FreeSlots().ShouldBe(1);
        Fill(quota);
        quota.FreeSlots().ShouldBe(0);

        Accept(quota).ShouldFailWith(QuotaErrors.NoFreeSlots);
        quota.FilledSlots.ShouldBe(2);
    }

    private static void Fill(SupervisorQuota quota) => Accept(quota).Get();

    /// <summary>Accepts a new student's application to the quota's supervisor.</summary>
    private static Result<Assignment> Accept(SupervisorQuota quota)
    {
        var list = PreferenceList.Create(quota.CampaignId, Guid.NewGuid(), TestData.Now);
        list.SetItems([TestData.Preference(quota.SupervisorId)], 1, TestData.Now).ShouldSucceed();
        list.Submit(TestData.Now).ShouldSucceed();

        return list.AcceptItem(list.ItemAt(1).Id, quota, studentAssigned: false, TestData.Now);
    }
}
