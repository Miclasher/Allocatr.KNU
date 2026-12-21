using Domain.Structure;

namespace Domain.UnitTests.Structure;

public sealed class OrganizationalUnitTests
{
    private static readonly UnitDetails Details = new("CODE", "Назва", "Name", "Скор.");

    [Fact]
    public void CreateFaculty_Should_BeActiveWithDetails()
    {
        var faculty = Faculty.Create(Details, "Dean", TestData.Now);

        faculty.ShouldSatisfyAllConditions(
            () => new UnitDetails(faculty.Code, faculty.NameUa, faculty.NameEn, faculty.ShortName).ShouldBe(Details),
            () => faculty.DeanName.ShouldBe("Dean"),
            () => faculty.IsActive.ShouldBeTrue(),
            () => faculty.CreatedAt.ShouldBe(TestData.Now));
    }

    [Fact]
    public void CreateDepartment_Should_BelongToFaculty()
    {
        var facultyId = Guid.NewGuid();

        var department = Department.Create(facultyId, Details, "Head", TestData.Now);

        department.FacultyId.ShouldBe(facultyId);
        department.HeadName.ShouldBe("Head");
        department.Id.ShouldNotBe(Guid.Empty);
    }
}
