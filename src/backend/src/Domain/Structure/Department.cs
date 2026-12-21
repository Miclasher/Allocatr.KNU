namespace Domain.Structure;

public sealed class Department : OrganizationalUnit
{
    private Department(Guid facultyId, UnitDetails details, string headName, DateTime utcNow)
        : base(details, utcNow)
    {
        FacultyId = facultyId;
        HeadName = headName;
    }

    // For EF Core
    private Department()
    {
    }

    public Guid FacultyId { get; private set; }
    public string HeadName { get; private set; }

    public static Department Create(Guid facultyId, UnitDetails details, string headName, DateTime utcNow) =>
        new(facultyId, details, headName, utcNow);
}
