using Application.Abstractions.Data;
using Domain.Allocation;
using Domain.Auditing;
using Domain.Campaigns;
using Domain.Documents;
using Domain.Notifications;
using Domain.Research;
using Domain.Structure;
using Domain.Topics;
using Domain.Users;
using Infrastructure.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SharedKernel;

namespace Infrastructure.Database;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IDomainEventsDispatcher domainEventsDispatcher)
    : DbContext(options), IUnitOfWork
{
    public DbSet<OrganizationalUnit> OrganizationalUnits => Set<OrganizationalUnit>();
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<EducationalProgram> EducationalPrograms => Set<EducationalProgram>();
    public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();
    public DbSet<ResearchInterest> ResearchInterests => Set<ResearchInterest>();
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<SupervisorProfile> SupervisorProfiles => Set<SupervisorProfile>();
    public DbSet<AdminProfile> AdminProfiles => Set<AdminProfile>();
    public DbSet<SupervisorRoleRequest> SupervisorRoleRequests => Set<SupervisorRoleRequest>();
    public DbSet<AllocationCampaign> Campaigns => Set<AllocationCampaign>();
    public DbSet<SupervisorQuota> SupervisorQuotas => Set<SupervisorQuota>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<PreferenceList> PreferenceLists => Set<PreferenceList>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<TopicProposal> TopicProposals => Set<TopicProposal>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<GeneratedDocument> GeneratedDocuments => Set<GeneratedDocument>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.HasDefaultSchema(Schemas.Default);

        UseClientGeneratedIds(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(ColumnLengths.Enum);
    }

    /// <summary>
    /// Entities create their own ids. Without this, EF Core would take a new child with an id, added to a tracked
    /// aggregate, for an existing row and update it instead of inserting it.
    /// </summary>
    private static void UseClientGeneratedIds(ModelBuilder modelBuilder)
    {
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes()
            .Where(type => type.BaseType is null && typeof(Entity<Guid>).IsAssignableFrom(type.ClrType)))
        {
            entityType.FindProperty(nameof(Entity<Guid>.Id))!.ValueGenerated = ValueGenerated.Never;
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        List<IDomainEvent> domainEvents = ExtractDomainEvents();
        int result = await base.SaveChangesAsync(cancellationToken);

        await PublishDomainEventsAsync(domainEvents);

        return result;
    }

    private async Task PublishDomainEventsAsync(IEnumerable<IDomainEvent> domainEvents)
    {
        await domainEventsDispatcher.DispatchAsync(domainEvents);
    }

    private List<IDomainEvent> ExtractDomainEvents()
    {
        var domainEvents = ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                // A copy: DomainEvents is a live view that ClearDomainEvents empties.
                IDomainEvent[] domainEvents = [.. entity.DomainEvents];

                entity.ClearDomainEvents();

                return domainEvents;
            })
            .ToList();
        return domainEvents;
    }
}
