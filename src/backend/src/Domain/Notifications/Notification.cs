using SharedKernel;

namespace Domain.Notifications;

/// <summary>Created only by domain-event handlers that the outbox processor runs.</summary>
public sealed class Notification : Entity<Guid>
{
    private Notification(Guid recipientId, NotificationType type, NotificationContent content, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        RecipientId = recipientId;
        Type = type;
        Title = content.Title;
        Body = content.Body;
        Link = content.Link;
        Payload = content.Payload;
        CreatedAt = utcNow;
    }

    // For EF Core
    private Notification()
    {
    }

    /// <summary>The <c>UserAccount</c> the notification is addressed to.</summary>
    public Guid RecipientId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; }
    public string? Body { get; private set; }
    public string? Link { get; private set; }

    /// <summary>Type-specific data as JSON.</summary>
    public string? Payload { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    public static Notification Create(
        Guid recipientId,
        NotificationType type,
        NotificationContent content,
        DateTime utcNow) =>
        new(recipientId, type, content, utcNow);

    /// <summary>Keeps the time of the first read when called again.</summary>
    public void MarkRead(DateTime utcNow) => ReadAt ??= utcNow;
}
