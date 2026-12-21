using Domain.Campaigns;
using SharedKernel;

namespace Domain.Allocation;

/// <summary>
/// A student's applications in priority order. After submission only one application at a time is
/// <see cref="PreferenceItemStatus.Pending"/>; a rejection passes the turn to the next one by rank.
/// </summary>
public sealed class PreferenceList : Entity<Guid>
{
    private readonly List<PreferenceItem> _items = [];

    private PreferenceList(Guid campaignId, Guid studentId, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        CampaignId = campaignId;
        StudentId = studentId;
        Status = PreferenceListStatus.Draft;
        UpdatedAt = utcNow;
    }

    // For EF Core
    private PreferenceList()
    {
    }

    public Guid CampaignId { get; private set; }
    public Guid StudentId { get; private set; }
    public PreferenceListStatus Status { get; private set; }
    public DateTime? SubmittedAt { get; private set; }

    /// <summary>Every change updates this row, so concurrent changes to different items conflict.</summary>
    public DateTime UpdatedAt { get; private set; }
    public IReadOnlyCollection<PreferenceItem> Items => _items.AsReadOnly();

    public static PreferenceList Create(Guid campaignId, Guid studentId, DateTime utcNow) =>
        new(campaignId, studentId, utcNow);

    /// <summary>Replaces the list. The order of <paramref name="drafts"/> is the priority order.</summary>
    /// <remarks>
    /// A submitted list stays submitted, but it can't be edited after a supervisor's decision.
    /// A withdrawn application that is still in the list stays withdrawn.
    /// </remarks>
    public Result SetItems(IReadOnlyList<PreferenceDraft> drafts, int maxPreferences, DateTime utcNow)
    {
        if (ValidateEdit(drafts, maxPreferences) is Failure(var error))
        {
            return error;
        }

        Guid? pendingItemId = _items.Find(item => item.Status == PreferenceItemStatus.Pending)?.Id;

        _items.RemoveAll(item => drafts.All(draft => draft.SupervisorId != item.SupervisorId));

        for (int index = 0; index < drafts.Count; index++)
        {
            PreferenceDraft draft = drafts[index];
            PreferenceItem? item = _items.Find(existing => existing.SupervisorId == draft.SupervisorId);

            if (item is null)
            {
                item = new PreferenceItem(Id, draft.SupervisorId);
                _items.Add(item);
            }

            item.Edit(index + 1, draft);
        }

        if (Status == PreferenceListStatus.Submitted)
        {
            StartCascade(pendingItemId);
        }

        UpdatedAt = utcNow;

        return new Success();
    }

    public Result Submit(DateTime utcNow)
    {
        if (Status != PreferenceListStatus.Draft)
        {
            return PreferenceErrors.NotDraft;
        }

        if (_items.Count == 0)
        {
            return PreferenceErrors.Empty;
        }

        Status = PreferenceListStatus.Submitted;
        SubmittedAt = utcNow;
        UpdatedAt = utcNow;
        Raise(new PreferenceListSubmittedDomainEvent(Id));
        StartCascade(previousPendingItemId: null);

        return new Success();
    }

    /// <summary>Takes back the whole submission: the list becomes a draft again and its items count as not sent.</summary>
    public Result Withdraw(DateTime utcNow)
    {
        if (Status != PreferenceListStatus.Submitted)
        {
            return PreferenceErrors.NotSubmitted;
        }

        foreach (PreferenceItem item in _items)
        {
            item.Reset();
        }

        Status = PreferenceListStatus.Draft;
        SubmittedAt = null;
        UpdatedAt = utcNow;
        Raise(new PreferenceListWithdrawnDomainEvent(Id));

        return new Success();
    }

    /// <summary>Accepts an application: takes a slot, cancels the student's other applications and locks the list.</summary>
    /// <param name="itemId">The application to accept.</param>
    /// <param name="quota">The quota of the supervisor the application is addressed to.</param>
    /// <param name="studentAssigned">Whether the student already has an active assignment in the campaign.</param>
    /// <param name="utcNow">The current time.</param>
    public Result<Assignment> AcceptItem(Guid itemId, SupervisorQuota quota, bool studentAssigned, DateTime utcNow)
    {
        PreferenceItem? item = _items.Find(existing => existing.Id == itemId);

        if (EnsurePending(item, itemId) is Failure(var error))
        {
            return error;
        }

        if (studentAssigned)
        {
            return AssignmentErrors.StudentAlreadyAssigned;
        }

        if (quota.OccupySlot(CampaignId, item!.SupervisorId) is Failure(var quotaError))
        {
            return quotaError;
        }

        item.Accept(utcNow);
        Lock(utcNow);
        Raise(new ApplicationAcceptedDomainEvent(itemId));

        return Assignment.FromApplication(this, item, utcNow);
    }

    /// <summary>Rejects an application and passes the turn to the student's next choice.</summary>
    public Result RejectItem(Guid itemId, string? comment, DateTime utcNow)
    {
        PreferenceItem? item = _items.Find(existing => existing.Id == itemId);

        if (EnsurePending(item, itemId) is Failure(var error))
        {
            return error;
        }

        item!.Reject(comment, utcNow);
        UpdatedAt = utcNow;
        Raise(new ApplicationRejectedDomainEvent(itemId));
        PromoteNext();

        return new Success();
    }

    /// <summary>Withdraws a single application. If it was the pending one, the next choice takes its turn.</summary>
    public Result WithdrawItem(Guid itemId, DateTime utcNow)
    {
        PreferenceItem? item = _items.Find(existing => existing.Id == itemId);

        if (item is null)
        {
            return PreferenceErrors.ApplicationNotFound(itemId);
        }

        if (item.Withdraw() is Failure(var error))
        {
            return error;
        }

        UpdatedAt = utcNow;
        PromoteNext();

        return new Success();
    }

    /// <summary>Closes the list once the student is assigned.</summary>
    internal void Lock(DateTime utcNow)
    {
        foreach (PreferenceItem item in _items)
        {
            item.Cancel();
        }

        Status = PreferenceListStatus.Locked;
        UpdatedAt = utcNow;
    }

    private static Result EnsurePending(PreferenceItem? item, Guid itemId) => item?.Status switch
    {
        null when item is null => PreferenceErrors.ApplicationNotFound(itemId),
        PreferenceItemStatus.Pending => new Success(),
        _ => PreferenceErrors.ApplicationNotPending
    };

    private Result ValidateEdit(IReadOnlyList<PreferenceDraft> drafts, int maxPreferences)
    {
        if (Status == PreferenceListStatus.Locked)
        {
            return PreferenceErrors.Locked;
        }

        if (_items.Any(item => item.DecidedAt is not null))
        {
            return PreferenceErrors.AlreadyReviewed;
        }

        if (drafts.Count > maxPreferences)
        {
            return PreferenceErrors.TooManyItems;
        }

        if (drafts.DistinctBy(draft => draft.SupervisorId).Count() != drafts.Count)
        {
            return PreferenceErrors.DuplicateSupervisor;
        }

        if (Status == PreferenceListStatus.Submitted && drafts.Count == 0)
        {
            return PreferenceErrors.Empty;
        }

        return new Success();
    }

    /// <summary>Queues every item that isn't withdrawn and makes the first one pending.</summary>
    private void StartCascade(Guid? previousPendingItemId)
    {
        PreferenceItem[] active =
        [
            .. _items.Where(item => item.Status != PreferenceItemStatus.Withdrawn).OrderBy(item => item.Rank)
        ];

        if (active.Length == 0)
        {
            return;
        }

        foreach (PreferenceItem item in active)
        {
            item.Queue();
        }

        PreferenceItem first = active[0];
        first.MakePending();

        // The supervisor already knows about an application that stays pending after an edit.
        if (first.Id != previousPendingItemId)
        {
            Raise(new ApplicationReceivedDomainEvent(first.Id));
        }
    }

    private void PromoteNext()
    {
        if (_items.Any(item => item.Status == PreferenceItemStatus.Pending))
        {
            return;
        }

        PreferenceItem? next = _items
            .Where(item => item.Status == PreferenceItemStatus.Queued)
            .MinBy(item => item.Rank);

        if (next is null)
        {
            return;
        }

        next.MakePending();
        Raise(new ApplicationReceivedDomainEvent(next.Id));
    }
}
