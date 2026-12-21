using SharedKernel;

namespace Domain.Structure;

public static class EducationalProgramErrors
{
    public static readonly Error DepartmentsRequired = Error.Problem(
        "Programs.DepartmentsRequired",
        "A program must be supported by at least one department");

    public static readonly Error DepartmentsFromDifferentFaculties = Error.Conflict(
        "Programs.DepartmentsFromDifferentFaculties",
        "All departments of a program must belong to the program's faculty");

    public static readonly Error DepartmentInUse = Error.Conflict(
        "Programs.DepartmentInUse",
        "A department assigned to one of the program's groups can't be removed from the program");

    public static Error NotFound(Guid programId) => Error.NotFound(
        "Programs.NotFound",
        $"The program with the Id = '{programId}' was not found");
}
