using SharedKernel;

namespace Domain.Structure;

public sealed class StudentGroup : Entity<Guid>
{
    private StudentGroup(Guid programId, string code, int admissionYear, int studyYear)
        : base(Guid.CreateVersion7())
    {
        ProgramId = programId;
        Code = code;
        AdmissionYear = admissionYear;
        StudyYear = studyYear;
        IsActive = true;
    }

    // For EF Core
    private StudentGroup()
    {
    }

    public Guid ProgramId { get; private set; }
    public string Code { get; private set; }
    public int AdmissionYear { get; private set; }
    public int StudyYear { get; private set; }

    /// <summary>Null until a department is chosen, at admission or later.</summary>
    public Guid? DepartmentId { get; private set; }
    public DateTime? DepartmentAssignedAt { get; private set; }
    public bool IsActive { get; private set; }

    public static StudentGroup Create(Guid programId, string code, int admissionYear, int studyYear) =>
        new(programId, code, admissionYear, studyYear);

    /// <param name="program">The group's own program, with its departments loaded.</param>
    /// <param name="departmentId">The department to assign; it must support the program.</param>
    /// <param name="utcNow">The current time.</param>
    public Result AssignDepartment(EducationalProgram program, Guid departmentId, DateTime utcNow)
    {
        if (program.Id != ProgramId || !program.IsSupportedBy(departmentId))
        {
            return StudentGroupErrors.DepartmentNotInProgram;
        }

        DepartmentId = departmentId;
        DepartmentAssignedAt = utcNow;

        return new Success();
    }
}
