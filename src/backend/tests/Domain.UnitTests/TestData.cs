using Domain.Allocation;
using Domain.Campaigns;
using Domain.Structure;
using Domain.Users;

namespace Domain.UnitTests;

/// <summary>Builds valid entities for the tests.</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime StageEnd = Now.AddDays(10);

    /// <summary>Unwraps a result that the test expects to be successful.</summary>
    public static T Get<T>(this Result<T> result) => result.Value.ShouldBeOfType<Success<T>>().Value;

    public static void ShouldSucceed(this Result result) => result.Value.ShouldBe(new Success());

    public static void ShouldFailWith(this Result result, Error error) => result.Value.ShouldBe(new Failure(error));

    public static void ShouldFailWith<T>(this Result<T> result, Error error) =>
        result.Value.ShouldBe(new Failure(error));

    public static Department Department(Guid? facultyId = null) => Domain.Structure.Department.Create(
        facultyId ?? Guid.NewGuid(),
        new UnitDetails("IPS", "Кафедра ІПС", "Department of IPS", "ІПС"),
        "Head",
        Now);

    public static EducationalProgram Program(params Department[] departments) =>
        EducationalProgram.Create(ProgramDetails(), departments.Length == 0 ? [Department()] : departments).Get();

    public static ProgramDetails ProgramDetails() =>
        new("F3", "Комп'ютерні науки", "122", DegreeLevel.Bachelor, 4);

    public static UserAccount User() =>
        UserAccount.Register(Email.Create("student@knu.ua").Get(), "Іван", "Франко", null, Now);

    public static StudentProfile Student() => StudentProfile.Create(Guid.NewGuid(), Guid.NewGuid(), "KB123456", Now);

    public static SupervisorProfile Supervisor(bool verified = true)
    {
        var supervisor = SupervisorProfile.Create(Guid.NewGuid(), "доцент", Department(), 5, Now);

        if (verified)
        {
            supervisor.Verify(Now).ShouldSucceed();
        }

        return supervisor;
    }

    public static AdminProfile Admin(params Permission[] permissions) =>
        AdminProfile.Create(Guid.NewGuid(), permissions, null, Now);

    public static AllocationCampaign Campaign(int inviteLimit = 3) => AllocationCampaign.Create(
        new CampaignDetails("Курсові 2026", WorkType.CourseWork, "2026/2027", 3, 5, inviteLimit),
        [Program()],
        Guid.NewGuid(),
        Now).Get();

    /// <summary>An active campaign whose first stage is open; the others are planned.</summary>
    public static AllocationCampaign ActiveCampaign(int inviteLimit = 3, params StageType[] stages)
    {
        AllocationCampaign campaign = Campaign(inviteLimit);
        campaign.SetStages([.. stages.Select(Stage)]).ShouldSucceed();
        campaign.Activate().ShouldSucceed();

        return campaign;
    }

    public static StageSchedule Stage(StageType type) => new(type, Now.AddDays(-1), StageEnd);

    public static SupervisorQuota Quota(int slots = 1) =>
        SupervisorQuota.Create(Guid.NewGuid(), Guid.NewGuid(), slots, Now);

    /// <summary>The quota of the supervisor at the given rank of the list.</summary>
    public static SupervisorQuota QuotaAt(this PreferenceList list, int rank, int slots = 1) =>
        SupervisorQuota.Create(list.CampaignId, list.ItemAt(rank).SupervisorId, slots, Now);

    public static SupervisorQuota QuotaFor(Invitation invitation, int slots = 1) =>
        SupervisorQuota.Create(invitation.CampaignId, invitation.SupervisorId, slots, Now);

    public static PreferenceList DraftList(int items)
    {
        var list = PreferenceList.Create(Guid.NewGuid(), Guid.NewGuid(), Now);
        list.SetItems([.. Enumerable.Range(1, items).Select(_ => Preference())], items, Now).ShouldSucceed();

        return list;
    }

    public static PreferenceList SubmittedList(int items)
    {
        PreferenceList list = DraftList(items);
        list.Submit(Now).ShouldSucceed();

        return list;
    }

    public static PreferenceDraft Preference(Guid? supervisorId = null) => new(supervisorId ?? Guid.NewGuid(), null);

    public static PreferenceItem ItemAt(this PreferenceList list, int rank) =>
        list.Items.Single(item => item.Rank == rank);

    public static Assignment Assignment()
    {
        PreferenceList list = SubmittedList(1);

        return list.AcceptItem(list.ItemAt(1).Id, list.QuotaAt(1), studentAssigned: false, Now).Get();
    }
}
