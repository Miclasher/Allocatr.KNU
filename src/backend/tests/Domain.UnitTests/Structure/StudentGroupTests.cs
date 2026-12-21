using Domain.Structure;

namespace Domain.UnitTests.Structure;

public sealed class StudentGroupTests
{
    [Fact]
    public void Create_Should_LeaveDepartmentUnassigned()
    {
        var group = StudentGroup.Create(Guid.NewGuid(), "КН-41", 2023, 4);

        group.DepartmentId.ShouldBeNull();
        group.DepartmentAssignedAt.ShouldBeNull();
        group.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void AssignDepartment_Should_SetDepartment_WhenItSupportsTheProgram()
    {
        Department department = TestData.Department();
        EducationalProgram program = TestData.Program(department);
        var group = StudentGroup.Create(program.Id, "КН-41", 2023, 4);

        group.AssignDepartment(program, department.Id, TestData.Now).ShouldSucceed();

        group.DepartmentId.ShouldBe(department.Id);
        group.DepartmentAssignedAt.ShouldBe(TestData.Now);
    }

    [Fact]
    public void AssignDepartment_Should_Fail_WhenDepartmentDoesNotSupportTheProgram()
    {
        EducationalProgram program = TestData.Program();
        var group = StudentGroup.Create(program.Id, "КН-41", 2023, 4);

        group.AssignDepartment(program, Guid.NewGuid(), TestData.Now)
            .ShouldFailWith(StudentGroupErrors.DepartmentNotInProgram);

        group.DepartmentId.ShouldBeNull();
    }

    [Fact]
    public void AssignDepartment_Should_Fail_WhenProgramIsNotTheGroupsProgram()
    {
        Department department = TestData.Department();
        var group = StudentGroup.Create(Guid.NewGuid(), "КН-41", 2023, 4);

        group.AssignDepartment(TestData.Program(department), department.Id, TestData.Now)
            .ShouldFailWith(StudentGroupErrors.DepartmentNotInProgram);
    }
}
