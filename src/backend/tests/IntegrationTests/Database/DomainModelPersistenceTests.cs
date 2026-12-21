using System.Globalization;
using Domain.Allocation;
using Domain.Auditing;
using Domain.Campaigns;
using Domain.Documents;
using Domain.Notifications;
using Domain.Research;
using Domain.Structure;
using Domain.Topics;
using Domain.Users;
using Infrastructure.Database;
using Infrastructure.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel;

namespace IntegrationTests.Database;

public sealed class DomainModelPersistenceTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly IServiceScopeFactory _scopes = factory.Services.GetRequiredService<IServiceScopeFactory>();

    [Fact]
    public async Task Migrations_Should_MatchTheModel()
    {
        await InDatabase(async db =>
        {
            db.Database.HasPendingModelChanges().ShouldBeFalse();
            (await db.Database.GetAppliedMigrationsAsync()).ShouldNotBeEmpty();
            (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
        });
    }

    [Fact]
    public async Task SaveChanges_Should_DispatchDomainEventsOnce()
    {
        var dispatcher = new RecordingDispatcher();
        UserAccount user = User();
        await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
        await using var db = new ApplicationDbContext(
            scope.ServiceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>(), dispatcher);

        db.Add(user);
        await db.SaveChangesAsync();
        await db.SaveChangesAsync();

        dispatcher.Events.ShouldBe([new UserRegisteredDomainEvent(user.Id)]);
    }

    [Fact]
    public async Task UserWithProfiles_Should_RoundTrip()
    {
        World world = await SeedAsync();
        var interest = ResearchInterest.Create(Unique("AI"));

        await InDatabase(async db =>
        {
            db.Add(interest);
            StudentProfile student = await db.StudentProfiles.SingleAsync(profile => profile.Id == world.StudentId);
            AdminProfile admin = await db.AdminProfiles.SingleAsync(profile => profile.Id == world.AdminId);
            student.SetInterests([interest]);
            student.UpdateDetails("bio", "statement", ["https://a", "https://b"]);
            student.SetEmbedding([0.5f, 1f], Now);
            student.SetGpa(91.25m, admin, Now).Value.ShouldBe(new Success());
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
        {
            Email email = Get(Email.Create(world.StudentEmail));
            UserAccount user = await db.Users.Include(account => account.Profiles)
                .SingleAsync(account => account.CorpEmail == email);
            user.HasRole(RoleType.Student).ShouldBeTrue();

            StudentProfile student = await db.StudentProfiles.Include(profile => profile.Interests)
                .SingleAsync(profile => profile.Id == world.StudentId);
            student.Gpa.ShouldBe(91.25m);
            student.ContactLinks.ShouldBe(["https://a", "https://b"]);
            student.Embedding.ShouldBe([0.5f, 1f]);
            student.Interests.Single().Id.ShouldBe(interest.Id);

            AdminProfile admin = await db.AdminProfiles.SingleAsync(profile => profile.Id == world.AdminId);
            admin.Permissions.ShouldBe([Permission.ManageGpa, Permission.CorrectAllocation]);

            SupervisorProfile supervisor = await db.SupervisorProfiles.Include(profile => profile.Departments)
                .SingleAsync(profile => profile.Id == world.SupervisorIds[0]);
            supervisor.IsVerified().ShouldBeTrue();
            supervisor.Departments.Count.ShouldBe(1);
        });
    }

    [Fact]
    public async Task Campaign_Should_RoundTripWithStagesAndPrograms()
    {
        World world = await SeedAsync();

        await InDatabase(async db =>
        {
            AllocationCampaign campaign = await db.Campaigns
                .Include(item => item.Stages)
                .Include(item => item.Programs)
                .SingleAsync(item => item.Id == world.CampaignId);

            campaign.Programs.Count.ShouldBe(1);
            campaign.CurrentStage()!.Type.ShouldBe(StageType.DirectInvites);
            Get(campaign.AdvanceStage()).Opened.ShouldBe(StageType.PrioritySubmission);
            await db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task PreferenceCascade_Should_Persist()
    {
        World world = await SeedAsync();
        Guid listId = await CreateListAsync(world, submit: false);

        // Swaps the ranks and submits, starting from a list loaded from the database.
        await ChangeListAsync(listId, list =>
        {
            list.SetItems([new(world.SupervisorIds[1], null), new(world.SupervisorIds[0], null)], 5, Now)
                .Value.ShouldBe(new Success());
            list.Submit(Now).Value.ShouldBe(new Success());
        });
        await ChangeListAsync(listId, list =>
            list.RejectItem(ItemOf(list, world.SupervisorIds[1]).Id, "no", Now).Value.ShouldBe(new Success()));

        await InDatabase(async db =>
        {
            PreferenceList list = await LoadListAsync(db, listId);
            SupervisorQuota quota = await QuotaAsync(db, world, 0);
            db.Add(Get(list.AcceptItem(ItemOf(list, world.SupervisorIds[0]).Id, quota, studentAssigned: false, Now)));
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
        {
            PreferenceList list = await LoadListAsync(db, listId);
            list.Status.ShouldBe(PreferenceListStatus.Locked);
            ItemOf(list, world.SupervisorIds[1]).Status.ShouldBe(PreferenceItemStatus.Rejected);
            ItemOf(list, world.SupervisorIds[0]).Status.ShouldBe(PreferenceItemStatus.Accepted);
            (await QuotaAsync(db, world, 0)).FreeSlots().ShouldBe(0);
            Assignment assignment = await db.Assignments.SingleAsync(item => item.StudentId == world.StudentId);
            assignment.MatchedPreferenceRank.ShouldBe(2);
        });
    }

    [Fact]
    public async Task RemovedPreferenceItem_Should_BeDeleted()
    {
        World world = await SeedAsync();
        Guid listId = await CreateListAsync(world, submit: false);

        await ChangeListAsync(listId, list =>
            list.SetItems([new(world.SupervisorIds[1], null)], 5, Now).Value.ShouldBe(new Success()));

        await InDatabase(async db =>
            (await LoadListAsync(db, listId)).Items.Single().SupervisorId.ShouldBe(world.SupervisorIds[1]));
    }

    [Fact]
    public async Task TwoStudentsTakingTheLastSlot_Should_Conflict()
    {
        World world = await SeedAsync();
        Guid listId = await CreateListAsync(world, submit: true);
        Guid otherStudentId = await AddStudentAsync(world);

        await InDatabase(async first => await InDatabase(async second =>
        {
            SupervisorQuota staleQuota = await QuotaAsync(second, world, 0);

            PreferenceList list = await LoadListAsync(first, listId);
            SupervisorQuota quota = await QuotaAsync(first, world, 0);
            first.Add(Get(list.AcceptItem(ItemOf(list, world.SupervisorIds[0]).Id, quota, studentAssigned: false, Now)));
            await first.SaveChangesAsync();

            AdminProfile admin = await second.AdminProfiles.SingleAsync(profile => profile.Id == world.AdminId);
            second.Add(Get(Assignment.CreateManual(otherStudentId, staleQuota, admin, "late", Now)));
            await Should.ThrowAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        }));
    }

    [Fact]
    public async Task SecondActiveAssignment_Should_BeRejected()
    {
        World world = await SeedAsync();

        await InDatabase(async db =>
        {
            await AssignManuallyAsync(db, world, 0);
            await AssignManuallyAsync(db, world, 1);

            await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync());
        });
    }

    [Fact]
    public async Task ManualCorrection_Should_PersistInOneSave()
    {
        World world = await SeedAsync();
        await InDatabase(async db =>
        {
            await AssignManuallyAsync(db, world, 0);
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
        {
            Assignment current = await db.Assignments.SingleAsync(item => item.StudentId == world.StudentId);
            Assignment replacement = await AssignManuallyAsync(db, world, 1);
            current.Supersede(replacement, await QuotaAsync(db, world, 0)).Value.ShouldBe(new Success());
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
        {
            Assignment active = await db.Assignments
                .SingleAsync(item => item.StudentId == world.StudentId && item.Status == AssignmentStatus.Active);
            active.SupervisorId.ShouldBe(world.SupervisorIds[1]);
            active.ReplacesId.ShouldNotBeNull();
            (await QuotaAsync(db, world, 0)).FreeSlots().ShouldBe(1);
        });
    }

    [Fact]
    public async Task InvitationTopicDocumentAuditAndNotification_Should_RoundTrip()
    {
        World world = await SeedAsync();
        Guid documentId = Guid.Empty;
        AuditLogEntry entry = new([new AuditFieldChange("status", "\"PENDING\"", "\"ACCEPTED\"")])
        {
            OccurredAt = Now,
            ActorId = world.StudentUserId,
            ActorRole = RoleType.Student,
            CampaignId = world.CampaignId,
            Action = AuditAction.StatusChange,
            EntityType = nameof(Invitation),
            EntityId = Guid.NewGuid(),
            Outcome = AuditOutcome.Success,
            Severity = AuditSeverity.Info,
            Message = "Invitation accepted"
        };
        var notification = Notification.Create(
            world.StudentUserId,
            NotificationType.InvitationReceived,
            new NotificationContent("Title", Payload: "{\"a\": 1}"),
            Now);

        await InDatabase(async db =>
        {
            AllocationCampaign campaign = await db.Campaigns.Include(item => item.Stages)
                .SingleAsync(item => item.Id == world.CampaignId);
            SupervisorProfile supervisor = await db.SupervisorProfiles
                .SingleAsync(profile => profile.Id == world.SupervisorIds[0]);
            var draft = new InvitationDraft(world.StudentId, "Hello", Now.AddDays(1));
            Invitation invitation = Get(Invitation.Send(campaign, supervisor, draft, 0, studentAssigned: false, Now));
            Assignment assignment =
                Get(invitation.Accept(await QuotaAsync(db, world, 0), null, studentAssigned: false, Now));
            TopicProposal topic = Get(TopicProposal.Propose(
                assignment, null, world.StudentUserId, new TopicContent("Тема", "Topic", "Annotation"), Now));
            topic.Approve(null, Now).Value.ShouldBe(new Success());
            var template = DocumentTemplate.Create(
                world.DepartmentId, DocumentType.TopicApplication, "Template", 1, "body");
            GeneratedDocument document =
                Get(GeneratedDocument.Create(template, topic, FileFormat.Docx, "1.docx", "checksum", Now));
            documentId = document.Id;

            db.AddRange(invitation, assignment, topic, template, document, entry, notification);
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
        {
            GeneratedDocument document = await db.GeneratedDocuments.SingleAsync(item => item.Id == documentId);
            document.Format.ShouldBe(FileFormat.Docx);
            (await db.TopicProposals.SingleAsync(item => item.Id == document.TopicId)).Version.ShouldBe(1);
            (await db.Invitations.SingleAsync(item => item.StudentId == world.StudentId)).Status
                .ShouldBe(InvitationStatus.Accepted);
            AuditLogEntry savedEntry = await db.AuditLogEntries.SingleAsync(item => item.Id == entry.Id);
            savedEntry.Changes.Single().ShouldBe(new AuditFieldChange("status", "\"PENDING\"", "\"ACCEPTED\""));
            Notification savedNotification = await db.Notifications.SingleAsync(item => item.Id == notification.Id);
            savedNotification.Payload.ShouldBe("{\"a\": 1}");
        });
    }

    [Fact]
    public async Task SupervisorRequest_Should_RoundTrip()
    {
        World world = await SeedAsync();
        var request = SupervisorRoleRequest.Submit(world.StudentUserId, world.DepartmentId, "доцент", "why", Now);

        await InDatabase(async db =>
        {
            db.Add(request);
            await db.SaveChangesAsync();
        });

        await InDatabase(async db =>
            (await db.SupervisorRoleRequests.SingleAsync(item => item.Id == request.Id)).Status
                .ShouldBe(RequestStatus.Pending));
    }

    /// <summary>Saves a student, two verified supervisors with one slot each and an active campaign.</summary>
    private async Task<World> SeedAsync()
    {
        var faculty = Faculty.Create(Unit("FAC"), "Dean", Now);
        var department = Department.Create(faculty.Id, Unit("DEP"), "Head", Now);
        EducationalProgram program = Get(EducationalProgram.Create(
            new ProgramDetails(Unique("P"), "Program", "122", DegreeLevel.Bachelor, 4), [department]));
        var group = StudentGroup.Create(program.Id, Unique("G"), 2023, 4);
        group.AssignDepartment(program, department.Id, Now).Value.ShouldBe(new Success());

        UserAccount studentUser = User();
        var student = StudentProfile.Create(studentUser.Id, group.Id, Unique("KB"), Now);
        studentUser.AddProfile(student).Value.ShouldBe(new Success());

        UserAccount adminUser = User();
        var admin = AdminProfile.Create(
            adminUser.Id, [Permission.ManageGpa, Permission.CorrectAllocation], faculty.Id, Now);
        adminUser.AddProfile(admin).Value.ShouldBe(new Success());

        AllocationCampaign campaign = Get(AllocationCampaign.Create(
            new CampaignDetails("Campaign", WorkType.CourseWork, "2026/2027", 4, 5, 3), [program], admin.Id, Now));
        campaign.SetStages(
        [
            new StageSchedule(StageType.DirectInvites, Now.AddDays(-1), Now.AddDays(5)),
            new StageSchedule(StageType.PrioritySubmission, Now.AddDays(3), Now.AddDays(10))
        ]).Value.ShouldBe(new Success());
        campaign.Activate().Value.ShouldBe(new Success());

        var supervisorIds = new List<Guid>();

        await InDatabase(async db =>
        {
            db.AddRange(faculty, department, program, group, studentUser, adminUser, campaign);

            for (int i = 0; i < 2; i++)
            {
                UserAccount user = User();
                var supervisor = SupervisorProfile.Create(user.Id, "доцент", department, 1, Now);
                supervisor.Verify(Now).Value.ShouldBe(new Success());
                user.AddProfile(supervisor).Value.ShouldBe(new Success());
                db.AddRange(user, SupervisorQuota.Create(campaign.Id, supervisor.Id, 1, Now));
                supervisorIds.Add(supervisor.Id);
            }

            await db.SaveChangesAsync();
        });

        return new World(
            studentUser.Id,
            studentUser.CorpEmail.Value,
            student.Id,
            admin.Id,
            department.Id,
            campaign.Id,
            supervisorIds);
    }

    /// <summary>Adds another student to the seeded student's group.</summary>
    private async Task<Guid> AddStudentAsync(World world)
    {
        UserAccount user = User();

        await InDatabase(async db =>
        {
            StudentProfile classmate = await db.StudentProfiles.SingleAsync(profile => profile.Id == world.StudentId);
            user.AddProfile(StudentProfile.Create(user.Id, classmate.GroupId, Unique("KB"), Now))
                .Value.ShouldBe(new Success());
            db.Add(user);
            await db.SaveChangesAsync();
        });

        return user.Profiles.Single().Id;
    }

    private async Task<Guid> CreateListAsync(World world, bool submit)
    {
        var list = PreferenceList.Create(world.CampaignId, world.StudentId, Now);
        list.SetItems([.. world.SupervisorIds.Select(id => new PreferenceDraft(id, null))], 5, Now)
            .Value.ShouldBe(new Success());

        if (submit)
        {
            list.Submit(Now).Value.ShouldBe(new Success());
        }

        await InDatabase(async db =>
        {
            db.Add(list);
            await db.SaveChangesAsync();
        });

        return list.Id;
    }

    private Task ChangeListAsync(Guid listId, Action<PreferenceList> change) => InDatabase(async db =>
    {
        change(await LoadListAsync(db, listId));
        await db.SaveChangesAsync();
    });

    private static async Task<Assignment> AssignManuallyAsync(ApplicationDbContext db, World world, int supervisor)
    {
        AdminProfile admin = await db.AdminProfiles.SingleAsync(profile => profile.Id == world.AdminId);
        SupervisorQuota quota = await QuotaAsync(db, world, supervisor);
        Assignment assignment = Get(Assignment.CreateManual(world.StudentId, quota, admin, "reason", Now));
        db.Add(assignment);

        return assignment;
    }

    private static Task<PreferenceList> LoadListAsync(ApplicationDbContext db, Guid listId) =>
        db.PreferenceLists.Include(list => list.Items).SingleAsync(list => list.Id == listId);

    private static Task<SupervisorQuota> QuotaAsync(ApplicationDbContext db, World world, int supervisor)
    {
        Guid supervisorId = world.SupervisorIds[supervisor];

        return db.SupervisorQuotas
            .SingleAsync(quota => quota.CampaignId == world.CampaignId && quota.SupervisorId == supervisorId);
    }

    private static PreferenceItem ItemOf(PreferenceList list, Guid supervisorId) =>
        list.Items.Single(item => item.SupervisorId == supervisorId);

    private async Task InDatabase(Func<ApplicationDbContext, Task> action)
    {
        await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private static UserAccount User() =>
        UserAccount.Register(Get(Email.Create($"{Unique("u")}@knu.ua")), "Іван", "Франко", null, Now);

    private static UnitDetails Unit(string prefix) => new(Unique(prefix), "Назва", "Name", "Short");

    private static string Unique(string prefix) =>
        prefix + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..12];

    private static T Get<T>(Result<T> result) => result.Value.ShouldBeOfType<Success<T>>().Value;

    private sealed class RecordingDispatcher : IDomainEventsDispatcher
    {
        public List<IDomainEvent> Events { get; } = [];

        public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        {
            Events.AddRange(domainEvents);

            return Task.CompletedTask;
        }
    }

    private sealed record World(
        Guid StudentUserId,
        string StudentEmail,
        Guid StudentId,
        Guid AdminId,
        Guid DepartmentId,
        Guid CampaignId,
        List<Guid> SupervisorIds);
}
