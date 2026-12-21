using SharedKernel;

namespace Domain.Users;

public sealed class SupervisorRoleRequest : Entity<Guid>
{
    private SupervisorRoleRequest(
        Guid userId,
        Guid departmentId,
        string position,
        string justification,
        DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        UserId = userId;
        DepartmentId = departmentId;
        Position = position;
        Justification = justification;
        Status = RequestStatus.Pending;
        SubmittedAt = utcNow;
    }

    // For EF Core
    private SupervisorRoleRequest()
    {
    }

    public Guid UserId { get; private set; }
    public Guid DepartmentId { get; private set; }
    public RequestStatus Status { get; private set; }
    public string Position { get; private set; }
    public string Justification { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid? ReviewedById { get; private set; }
    public string? ReviewComment { get; private set; }

    public static SupervisorRoleRequest Submit(
        Guid userId,
        Guid departmentId,
        string position,
        string justification,
        DateTime utcNow)
    {
        var request = new SupervisorRoleRequest(userId, departmentId, position, justification, utcNow);
        request.Raise(new SupervisorRoleRequestSubmittedDomainEvent(request.Id));

        return request;
    }

    public Result Approve(AdminProfile admin, DateTime utcNow) =>
        Review(RequestStatus.Approved, admin, null, new SupervisorRoleRequestApprovedDomainEvent(Id), utcNow);

    public Result Reject(AdminProfile admin, string reason, DateTime utcNow) =>
        Review(RequestStatus.Rejected, admin, reason, new SupervisorRoleRequestRejectedDomainEvent(Id), utcNow);

    private Result Review(
        RequestStatus decision,
        AdminProfile admin,
        string? comment,
        IDomainEvent domainEvent,
        DateTime utcNow)
    {
        if (!admin.Can(Permission.VerifySupervisors))
        {
            return ProfileErrors.PermissionRequired(Permission.VerifySupervisors);
        }

        if (Status != RequestStatus.Pending)
        {
            return SupervisorRoleRequestErrors.NotPending;
        }

        Status = decision;
        ReviewedById = admin.Id;
        ReviewedAt = utcNow;
        ReviewComment = comment;
        Raise(domainEvent);

        return new Success();
    }
}
