using System.Net.Mail;
using SharedKernel;

namespace Domain.Users;

/// <summary>A corporate email address, normalized to lower case.</summary>
public sealed record Email
{
    public const int MaxLength = 254;

    private static readonly string[] AllowedDomains = ["knu.ua", "student.knu.ua"];

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Email> Create(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        // MailAddress also accepts "Name <a@b>", so the parsed address must equal the whole input.
        if (trimmed.Length > MaxLength ||
            !MailAddress.TryCreate(trimmed, out MailAddress? address) ||
            address.Address != trimmed)
        {
            return UserErrors.InvalidEmail;
        }

        if (!AllowedDomains.Contains(address.Host, StringComparer.OrdinalIgnoreCase))
        {
            return UserErrors.EmailDomainNotAllowed;
        }

#pragma warning disable CA1308 // Emails are conventionally stored in lower case.
        return new Email(trimmed.ToLowerInvariant());
#pragma warning restore CA1308
    }

    /// <summary>Restores a value that was validated before it was stored.</summary>
    public static Email FromStorage(string value) => new(value);

    public override string ToString() => Value;
}
