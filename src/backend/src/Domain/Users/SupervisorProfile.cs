using Domain.Structure;
using SharedKernel;

namespace Domain.Users;

public sealed class SupervisorProfile : AcademicProfile
{
    private readonly List<Department> _departments = [];

    private SupervisorProfile(
        Guid userId,
        string position,
        Department department,
        int defaultSlotCapacity,
        DateTime utcNow)
        : base(userId, RoleType.Supervisor, utcNow)
    {
        Position = position;
        DefaultSlotCapacity = defaultSlotCapacity;
        VerificationStatus = VerificationStatus.Unverified;
        _departments.Add(department);
    }

    // For EF Core
    private SupervisorProfile()
    {
    }

    public string Position { get; private set; }
    public string? AcademicDegree { get; private set; }
    public string? AcademicTitle { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public int DefaultSlotCapacity { get; private set; }
    public IReadOnlyCollection<Department> Departments => _departments.AsReadOnly();

    public static SupervisorProfile Create(
        Guid userId,
        string position,
        Department department,
        int defaultSlotCapacity,
        DateTime utcNow) =>
        new(userId, position, department, defaultSlotCapacity, utcNow);

    /// <summary>Only an active, verified supervisor can take part in campaigns.</summary>
    public bool IsVerified() => IsActive && VerificationStatus == VerificationStatus.Verified;

    public void UpdatePosition(string position, string? academicDegree, string? academicTitle)
    {
        Position = position;
        AcademicDegree = academicDegree;
        AcademicTitle = academicTitle;
    }

    public void AddDepartment(Department department)
    {
        if (_departments.All(existing => existing.Id != department.Id))
        {
            _departments.Add(department);
        }
    }

    public Result Verify(DateTime utcNow)
    {
        if (VerificationStatus == VerificationStatus.Verified)
        {
            return ProfileErrors.AlreadyVerified;
        }

        VerificationStatus = VerificationStatus.Verified;
        VerifiedAt = utcNow;
        Raise(new SupervisorVerifiedDomainEvent(Id, UserId));

        return new Success();
    }

    public Result RevokeVerification()
    {
        if (VerificationStatus != VerificationStatus.Verified)
        {
            return ProfileErrors.NotVerified;
        }

        VerificationStatus = VerificationStatus.Revoked;
        VerifiedAt = null;
        Raise(new SupervisorVerificationRevokedDomainEvent(Id, UserId));

        return new Success();
    }
}
