using Domain.Campaigns;
using Domain.Structure;

namespace Domain.UnitTests.Campaigns;

public sealed class AllocationCampaignTests
{
    private static readonly CampaignDetails Details =
        new("Курсові 2026", WorkType.CourseWork, "2026/2027", 3, 5, 4);

    [Fact]
    public void Create_Should_CreateDraftWithDistinctPrograms()
    {
        EducationalProgram program = TestData.Program();
        var organizerId = Guid.NewGuid();

        AllocationCampaign campaign =
            AllocationCampaign.Create(Details, [program, program], organizerId, TestData.Now).Get();

        campaign.Status.ShouldBe(CampaignStatus.Draft);
        campaign.Programs.ShouldBe([program]);
        campaign.OrganizerId.ShouldBe(organizerId);
        campaign.InviteLimitPerSupervisor.ShouldBe(4);
        campaign.CurrentStage().ShouldBeNull();
        campaign.DomainEvents.ShouldBe([new CampaignCreatedDomainEvent(campaign.Id)]);
    }

    [Fact]
    public void Create_Should_Fail_WhenThereAreNoPrograms()
    {
        AllocationCampaign.Create(Details, [], Guid.NewGuid(), TestData.Now)
            .ShouldFailWith(CampaignErrors.ProgramsRequired);
    }

    [Fact]
    public void SetStages_Should_ReplaceStagesInTypeOrder()
    {
        AllocationCampaign campaign = TestData.Campaign();
        campaign.SetStages([TestData.Stage(StageType.Documents)]).ShouldSucceed();

        campaign.SetStages([TestData.Stage(StageType.DirectInvites), TestData.Stage(StageType.QuotaSetup)])
            .ShouldSucceed();

        campaign.Stages.OrderBy(stage => stage.OrderIndex).Select(stage => stage.Type)
            .ShouldBe([StageType.QuotaSetup, StageType.DirectInvites]);
        campaign.Stages.ShouldAllBe(stage => stage.Status == StageStatus.Planned);
    }

    [Fact]
    public void SetStages_Should_Fail_WhenEmpty()
    {
        TestData.Campaign().SetStages([]).ShouldFailWith(CampaignErrors.StagesRequired);
    }

    [Fact]
    public void SetStages_Should_Fail_WhenTypeRepeats()
    {
        TestData.Campaign().SetStages([TestData.Stage(StageType.Documents), TestData.Stage(StageType.Documents)])
            .ShouldFailWith(CampaignErrors.DuplicateStage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SetStages_Should_Fail_WhenStageDoesNotEndAfterItStarts(int lengthInDays)
    {
        var stage = new StageSchedule(StageType.Documents, TestData.Now, TestData.Now.AddDays(lengthInDays));

        TestData.Campaign().SetStages([stage]).ShouldFailWith(CampaignErrors.InvalidStagePeriod);
    }

    [Fact]
    public void SetStages_Should_Fail_WhenCampaignIsActive()
    {
        TestData.ActiveCampaign(stages: StageType.QuotaSetup).SetStages([TestData.Stage(StageType.Documents)])
            .ShouldFailWith(CampaignErrors.NotDraft);
    }

    [Fact]
    public void Activate_Should_OpenFirstStage()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(3, StageType.QuotaSetup, StageType.DirectInvites);

        campaign.Status.ShouldBe(CampaignStatus.Active);
        campaign.CurrentStage()!.Type.ShouldBe(StageType.QuotaSetup);
        campaign.DomainEvents.ShouldContain(new CampaignActivatedDomainEvent(campaign.Id));
        campaign.Activate().ShouldFailWith(CampaignErrors.NotDraft);
    }

    [Fact]
    public void Activate_Should_Fail_WhenThereAreNoStages()
    {
        AllocationCampaign campaign = TestData.Campaign();

        campaign.Activate().ShouldFailWith(CampaignErrors.StagesRequired);

        campaign.Status.ShouldBe(CampaignStatus.Draft);
    }

    [Fact]
    public void AdvanceStage_Should_CloseCurrentAndOpenNext()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(3, StageType.QuotaSetup, StageType.DirectInvites);

        StageTransition transition = campaign.AdvanceStage().Get();

        transition.Closed.ShouldBe([StageType.QuotaSetup]);
        transition.Opened.ShouldBe(StageType.DirectInvites);
        campaign.CurrentStage()!.Type.ShouldBe(StageType.DirectInvites);
        campaign.Stages.Single(stage => stage.Type == StageType.QuotaSetup).Status.ShouldBe(StageStatus.Closed);
        campaign.DomainEvents.OfType<CampaignStageChangedDomainEvent>().Single().Opened
            .ShouldBe(StageType.DirectInvites);
    }

    [Fact]
    public void AdvanceStage_Should_Fail_WhenLastStageIsOpen()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(stages: StageType.Documents);

        campaign.AdvanceStage().ShouldFailWith(CampaignErrors.NoNextStage);

        campaign.CurrentStage()!.Type.ShouldBe(StageType.Documents);
    }

    [Fact]
    public void AdvanceStage_Should_Fail_WhenCampaignIsDraft()
    {
        TestData.Campaign().AdvanceStage().ShouldFailWith(CampaignErrors.NotActive);
    }

    [Fact]
    public void EnsureStageOpen_Should_AllowOnlyOpenStageBeforeItsEnd()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(3, StageType.QuotaSetup, StageType.DirectInvites);

        campaign.EnsureStageOpen(StageType.QuotaSetup, TestData.Now).ShouldSucceed();
        campaign.EnsureStageOpen(StageType.QuotaSetup, TestData.StageEnd.AddTicks(-1)).ShouldSucceed();
        campaign.EnsureStageOpen(StageType.QuotaSetup, TestData.StageEnd).ShouldFailWith(CampaignErrors.StageClosed);
        campaign.EnsureStageOpen(StageType.DirectInvites, TestData.Now).ShouldFailWith(CampaignErrors.StageClosed);
        campaign.EnsureStageOpen(StageType.Documents, TestData.Now).ShouldFailWith(CampaignErrors.StageClosed);
    }

    [Fact]
    public void EnsureStageOpen_Should_Fail_AfterStageIsClosed()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(3, StageType.QuotaSetup, StageType.DirectInvites);
        campaign.AdvanceStage().Get();

        campaign.EnsureStageOpen(StageType.QuotaSetup, TestData.Now).ShouldFailWith(CampaignErrors.StageClosed);
        campaign.EnsureStageOpen(StageType.DirectInvites, TestData.Now).ShouldSucceed();
    }

    [Fact]
    public void EnsureStageOpen_Should_AllowStageOpenedBeforeItsStart()
    {
        AllocationCampaign campaign = TestData.ActiveCampaign(stages: StageType.QuotaSetup);

        campaign.EnsureStageOpen(StageType.QuotaSetup, TestData.Now.AddDays(-5)).ShouldSucceed();
    }
}
