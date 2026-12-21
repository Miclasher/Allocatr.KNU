using SharedKernel;

namespace Domain.Users;

/// <summary>The student's program and department come from the group and aren't stored here.</summary>
public sealed class StudentProfile : AcademicProfile
{
    private StudentProfile(Guid userId, Guid groupId, string studentCardNumber, DateTime utcNow)
        : base(userId, RoleType.Student, utcNow)
    {
        GroupId = groupId;
        StudentCardNumber = studentCardNumber;
    }

    // For EF Core
    private StudentProfile()
    {
    }

    public Guid GroupId { get; private set; }
    public string StudentCardNumber { get; private set; }

    /// <summary>Null until an administrator enters it.</summary>
    public decimal? Gpa { get; private set; }
    public DateTime? GpaUpdatedAt { get; private set; }
    public Guid? GpaUpdatedById { get; private set; }

    public static StudentProfile Create(Guid userId, Guid groupId, string studentCardNumber, DateTime utcNow) =>
        new(userId, groupId, studentCardNumber, utcNow);

    public Result SetGpa(decimal? gpa, AdminProfile admin, DateTime utcNow)
    {
        if (!admin.Can(Permission.ManageGpa))
        {
            return ProfileErrors.PermissionRequired(Permission.ManageGpa);
        }

        Gpa = gpa;
        GpaUpdatedAt = utcNow;
        GpaUpdatedById = admin.Id;
        Raise(new StudentGpaChangedDomainEvent(Id));

        return new Success();
    }
}
