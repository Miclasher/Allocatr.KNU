using Domain.Auditing;

namespace Domain.UnitTests.Auditing;

public sealed class AuditLogEntryTests
{
    [Fact]
    public void Entry_Should_KeepFieldChanges()
    {
        var change = new AuditFieldChange("gpa", null, "91.5");

        var entry = new AuditLogEntry([change])
        {
            OccurredAt = TestData.Now,
            Action = AuditAction.Update,
            EntityType = "StudentProfile",
            Outcome = AuditOutcome.Success,
            Severity = AuditSeverity.Info,
            Message = "GPA changed"
        };

        entry.Id.ShouldNotBe(Guid.Empty);
        entry.ActorId.ShouldBeNull();
        entry.Changes.ShouldBe([change]);
    }
}
