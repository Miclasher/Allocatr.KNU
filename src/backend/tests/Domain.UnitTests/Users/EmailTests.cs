using Domain.Users;

namespace Domain.UnitTests.Users;

public sealed class EmailTests
{
    [Theory]
    [InlineData("ivan@knu.ua", "ivan@knu.ua")]
    [InlineData("  Ivan.Franko@Student.KNU.ua ", "ivan.franko@student.knu.ua")]
    public void Create_Should_Normalize(string input, string expected)
    {
        Email email = Email.Create(input).Get();

        email.Value.ShouldBe(expected);
        email.ToString().ShouldBe(expected);
    }

    [Fact]
    public void Create_Should_AcceptMaxLength_AndRejectLonger()
    {
        // A local part is limited to 64 characters by RFC 5321, but MailAddress accepts longer ones.
        string longest = new string('a', Email.MaxLength - "@knu.ua".Length) + "@knu.ua";

        Email.Create(longest).Get().Value.ShouldBe(longest);
        Email.Create("a" + longest).ShouldFailWith(UserErrors.InvalidEmail);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("knu.ua")]
    [InlineData("@knu.ua")]
    [InlineData("ivan@")]
    [InlineData("Ivan <ivan@knu.ua>")]
    public void Create_Should_Fail_WhenNotAnEmail(string? input)
    {
        Email.Create(input).ShouldFailWith(UserErrors.InvalidEmail);
    }

    [Theory]
    [InlineData("ivan@gmail.com")]
    [InlineData("ivan@evil-knu.ua")]
    [InlineData("ivan@other.knu.ua")]
    [InlineData("ivan@knu.ua.com")]
    public void Create_Should_Fail_WhenDomainIsNotAllowed(string input)
    {
        Email.Create(input).ShouldFailWith(UserErrors.EmailDomainNotAllowed);
    }

    [Fact]
    public void FromStorage_Should_EqualCreatedEmail()
    {
        Email.FromStorage("ivan@knu.ua").ShouldBe(Email.Create("Ivan@knu.ua").Get());
    }
}
