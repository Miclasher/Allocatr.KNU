using Domain.Notifications;

namespace Domain.UnitTests.Notifications;

public sealed class NotificationTests
{
    [Fact]
    public void MarkRead_Should_KeepFirstReadTime()
    {
        var notification = Notification.Create(
            Guid.NewGuid(),
            NotificationType.InvitationReceived,
            new NotificationContent("Нове запрошення", Link: "/s"),
            TestData.Now);
        notification.ReadAt.ShouldBeNull();

        notification.MarkRead(TestData.Now);
        notification.MarkRead(TestData.Now.AddDays(1));

        notification.ReadAt.ShouldBe(TestData.Now);
        notification.Title.ShouldBe("Нове запрошення");
        notification.Link.ShouldBe("/s");
    }
}
