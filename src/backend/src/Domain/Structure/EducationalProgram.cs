using SharedKernel;

namespace Domain.Structure;

public sealed class EducationalProgram : Entity<Guid>
{
    private readonly List<Department> _departments = [];

    private EducationalProgram(ProgramDetails details, IReadOnlyCollection<Department> departments)
        : base(Guid.CreateVersion7())
    {
        FacultyId = departments.First().FacultyId;
        Code = details.Code;
        Name = details.Name;
        SpecialtyCode = details.SpecialtyCode;
        DegreeLevel = details.DegreeLevel;
        DurationYears = details.DurationYears;
        IsActive = true;
        _departments.AddRange(departments);
    }

    // For EF Core
    private EducationalProgram()
    {
    }

    public Guid FacultyId { get; private set; }
    public string Code { get; private set; }
    public string Name { get; private set; }
    public string SpecialtyCode { get; private set; }
    public DegreeLevel DegreeLevel { get; private set; }
    public int DurationYears { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<Department> Departments => _departments.AsReadOnly();

    public static Result<EducationalProgram> Create(
        ProgramDetails details,
        IReadOnlyCollection<Department> departments)
    {
        Department[] distinct = [.. departments.DistinctBy(department => department.Id)];

        if (ValidateDepartments(distinct) is Failure(var error))
        {
            return error;
        }

        return new EducationalProgram(details, distinct);
    }

    /// <param name="departments">The new set of supporting departments.</param>
    /// <param name="departmentIdsUsedByGroups">Departments already assigned to this program's groups; they can't be removed.</param>
    public Result SetDepartments(
        IReadOnlyCollection<Department> departments,
        IReadOnlyCollection<Guid> departmentIdsUsedByGroups)
    {
        Department[] distinct = [.. departments.DistinctBy(department => department.Id)];

        if (ValidateDepartments(distinct) is Failure(var error))
        {
            return error;
        }

        if (distinct[0].FacultyId != FacultyId)
        {
            return EducationalProgramErrors.DepartmentsFromDifferentFaculties;
        }

        if (departmentIdsUsedByGroups.Except(distinct.Select(department => department.Id)).Any())
        {
            return EducationalProgramErrors.DepartmentInUse;
        }

        _departments.Clear();
        _departments.AddRange(distinct);

        return new Success();
    }

    public bool IsSupportedBy(Guid departmentId) =>
        _departments.Any(department => department.Id == departmentId);

    private static Result ValidateDepartments(Department[] departments)
    {
        if (departments.Length == 0)
        {
            return EducationalProgramErrors.DepartmentsRequired;
        }

        if (departments.Any(department => department.FacultyId != departments[0].FacultyId))
        {
            return EducationalProgramErrors.DepartmentsFromDifferentFaculties;
        }

        return new Success();
    }
}
