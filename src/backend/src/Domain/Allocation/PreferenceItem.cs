using SharedKernel;

namespace Domain.Allocation;

/// <summary>
/// A student's application to one supervisor. It changes only through <see cref="PreferenceList"/>,
/// which cascades the change to the other applications.
/// </summary>
public sealed class PreferenceItem : Entity<Guid>
{
    internal PreferenceItem(Guid preferenceListId, Guid supervisorId)
        : base(Guid.CreateVersion7())
    {
        PreferenceListId = preferenceListId;
        SupervisorId = supervisorId;
    }

    // For EF Core
    private PreferenceItem()
    {
    }

    public Guid PreferenceListId { get; private set; }
    public Guid SupervisorId { get; private set; }

    /// <summary>The priority, starting from 1. Supervisors must never see it.</summary>
    public int Rank { get; private set; }
    public string? Motivation { get; private set; }
    public decimal? SemanticScore { get; private set; }

    /// <summary>Null until the list is submitted.</summary>
    public PreferenceItemStatus? Status { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? DecisionComment { get; private set; }

    internal void Edit(int rank, PreferenceDraft draft)
    {
        Rank = rank;
        Motivation = draft.Motivation;
        SemanticScore = draft.SemanticScore;
    }

    internal void Queue() => Status = PreferenceItemStatus.Queued;

    internal void MakePending() => Status = PreferenceItemStatus.Pending;

    internal void Reset()
    {
        Status = null;
        DecidedAt = null;
        DecisionComment = null;
    }

    /// <summary>The list checks beforehand that the application is pending.</summary>
    internal void Accept(DateTime utcNow)
    {
        Status = PreferenceItemStatus.Accepted;
        DecidedAt = utcNow;
    }

    /// <summary>The list checks beforehand that the application is pending.</summary>
    internal void Reject(string? comment, DateTime utcNow)
    {
        Status = PreferenceItemStatus.Rejected;
        DecidedAt = utcNow;
        DecisionComment = comment;
    }

    internal Result Withdraw()
    {
        if (Status is not (PreferenceItemStatus.Pending or PreferenceItemStatus.Queued))
        {
            return PreferenceErrors.ApplicationNotPending;
        }

        Status = PreferenceItemStatus.Withdrawn;

        return new Success();
    }

    /// <summary>Cancels the application unless it already has a final status.</summary>
    internal void Cancel()
    {
        if (Status is null or PreferenceItemStatus.Queued or PreferenceItemStatus.Pending)
        {
            Status = PreferenceItemStatus.Cancelled;
        }
    }
}
