using Domain.Structure;

namespace Domain.UnitTests.Structure;

public sealed class EducationalProgramTests
{
    private static readonly Guid FacultyId = Guid.NewGuid();

    [Fact]
    public void Create_Should_KeepDetailsAndDistinctDepartments()
    {
        Department department = TestData.Department(FacultyId);

        EducationalProgram program =
            EducationalProgram.Create(TestData.ProgramDetails(), [department, department]).Get();

        program.FacultyId.ShouldBe(FacultyId);
        program.Code.ShouldBe("F3");
        program.DegreeLevel.ShouldBe(DegreeLevel.Bachelor);
        program.IsActive.ShouldBeTrue();
        program.Departments.ShouldBe([department]);
    }

    [Fact]
    public void Create_Should_Fail_WhenThereAreNoDepartments()
    {
        EducationalProgram.Create(TestData.ProgramDetails(), [])
            .ShouldFailWith(EducationalProgramErrors.DepartmentsRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenDepartmentsBelongToDifferentFaculties()
    {
        EducationalProgram.Create(TestData.ProgramDetails(), [TestData.Department(), TestData.Department()])
            .ShouldFailWith(EducationalProgramErrors.DepartmentsFromDifferentFaculties);
    }

    [Fact]
    public void SetDepartments_Should_ReplaceDepartments()
    {
        Department removed = TestData.Department(FacultyId);
        Department kept = TestData.Department(FacultyId);
        Department added = TestData.Department(FacultyId);
        EducationalProgram program = TestData.Program(removed, kept);

        program.SetDepartments([kept, added], [kept.Id]).ShouldSucceed();

        program.Departments.ShouldBe([kept, added]);
        program.IsSupportedBy(added.Id).ShouldBeTrue();
        program.IsSupportedBy(removed.Id).ShouldBeFalse();
    }

    [Fact]
    public void SetDepartments_Should_Fail_WhenEmpty()
    {
        TestData.Program().SetDepartments([], []).ShouldFailWith(EducationalProgramErrors.DepartmentsRequired);
    }

    [Fact]
    public void SetDepartments_Should_Fail_WhenDepartmentsBelongToAnotherFaculty()
    {
        TestData.Program().SetDepartments([TestData.Department()], [])
            .ShouldFailWith(EducationalProgramErrors.DepartmentsFromDifferentFaculties);
    }

    [Fact]
    public void SetDepartments_Should_Fail_WhenRemovedDepartmentIsUsedByGroup()
    {
        Department used = TestData.Department(FacultyId);
        EducationalProgram program = TestData.Program(used);

        program.SetDepartments([TestData.Department(FacultyId)], [used.Id])
            .ShouldFailWith(EducationalProgramErrors.DepartmentInUse);

        program.Departments.ShouldBe([used]);
    }
}
