using Domain.Structure;
using SharedKernel;

namespace Domain.Campaigns;

public sealed class AllocationCampaign : Entity<Guid>
{
    private readonly List<CampaignStage> _stages = [];
    private readonly List<EducationalProgram> _programs = [];

    private AllocationCampaign(
        CampaignDetails details,
        IReadOnlyCollection<EducationalProgram> programs,
        Guid organizerId,
        DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        Title = details.Title;
        WorkType = details.WorkType;
        AcademicYear = details.AcademicYear;
        TargetStudyYear = details.TargetStudyYear;
        MaxPreferences = details.MaxPreferences;
        InviteLimitPerSupervisor = details.InviteLimitPerSupervisor;
        Status = CampaignStatus.Draft;
        OrganizerId = organizerId;
        CreatedAt = utcNow;
        _programs.AddRange(programs);
    }

    // For EF Core
    private AllocationCampaign()
    {
    }

    public string Title { get; private set; }
    public WorkType WorkType { get; private set; }
    public string AcademicYear { get; private set; }
    public int TargetStudyYear { get; private set; }
    public CampaignStatus Status { get; private set; }
    public int MaxPreferences { get; private set; }
    public int InviteLimitPerSupervisor { get; private set; }

    /// <summary>The <c>AdminProfile</c> that created the campaign.</summary>
    public Guid OrganizerId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyCollection<CampaignStage> Stages => _stages.AsReadOnly();
    public IReadOnlyCollection<EducationalProgram> Programs => _programs.AsReadOnly();

    public static Result<AllocationCampaign> Create(
        CampaignDetails details,
        IReadOnlyCollection<EducationalProgram> programs,
        Guid organizerId,
        DateTime utcNow)
    {
        EducationalProgram[] distinct = [.. programs.DistinctBy(program => program.Id)];

        if (distinct.Length == 0)
        {
            return CampaignErrors.ProgramsRequired;
        }

        var campaign = new AllocationCampaign(details, distinct, organizerId, utcNow);
        campaign.Raise(new CampaignCreatedDomainEvent(campaign.Id));

        return campaign;
    }

    /// <summary>Replaces the stages of a draft. They follow the order of <see cref="StageType"/>; their dates may overlap.</summary>
    public Result SetStages(IReadOnlyCollection<StageSchedule> schedules)
    {
        if (Status != CampaignStatus.Draft)
        {
            return CampaignErrors.NotDraft;
        }

        if (schedules.Count == 0)
        {
            return CampaignErrors.StagesRequired;
        }

        if (schedules.DistinctBy(schedule => schedule.Type).Count() != schedules.Count)
        {
            return CampaignErrors.DuplicateStage;
        }

        if (schedules.Any(schedule => schedule.EndsAt <= schedule.StartsAt))
        {
            return CampaignErrors.InvalidStagePeriod;
        }

        _stages.Clear();
        _stages.AddRange(schedules
            .OrderBy(schedule => schedule.Type)
            .Select((schedule, index) => new CampaignStage(Id, schedule, index)));

        return new Success();
    }

    /// <summary>Starts the campaign and opens its first stage.</summary>
    public Result Activate()
    {
        if (Status != CampaignStatus.Draft)
        {
            return CampaignErrors.NotDraft;
        }

        CampaignStage? first = NextPlannedStage();

        if (first is null)
        {
            return CampaignErrors.StagesRequired;
        }

        Status = CampaignStatus.Active;
        first.Open();
        Raise(new CampaignActivatedDomainEvent(Id));

        return new Success();
    }

    public CampaignStage? CurrentStage() =>
        _stages.Where(stage => stage.Status == StageStatus.Open).MaxBy(stage => stage.OrderIndex);

    /// <summary>Closes every open stage and opens the next planned one. A closed stage can't be reopened.</summary>
    public Result<StageTransition> AdvanceStage()
    {
        if (Status != CampaignStatus.Active)
        {
            return CampaignErrors.NotActive;
        }

        CampaignStage? next = NextPlannedStage();

        if (next is null)
        {
            return CampaignErrors.NoNextStage;
        }

        CampaignStage[] open =
        [
            .. _stages.Where(stage => stage.Status == StageStatus.Open).OrderBy(stage => stage.OrderIndex)
        ];

        foreach (CampaignStage stage in open)
        {
            stage.Close();
        }

        next.Open();

        var transition = new StageTransition([.. open.Select(stage => stage.Type)], next.Type);
        Raise(new CampaignStageChangedDomainEvent(Id, transition.Closed, transition.Opened));

        return transition;
    }

    /// <summary>Guards every state change that belongs to a campaign stage.</summary>
    public Result EnsureStageOpen(StageType type, DateTime at)
    {
        if (Status == CampaignStatus.Active && _stages.Any(stage => stage.Type == type && stage.IsOpen(at)))
        {
            return new Success();
        }

        return CampaignErrors.StageClosed;
    }

    private CampaignStage? NextPlannedStage() =>
        _stages.Where(stage => stage.Status == StageStatus.Planned).MinBy(stage => stage.OrderIndex);
}
