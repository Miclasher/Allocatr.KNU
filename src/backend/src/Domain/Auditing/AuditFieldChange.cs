namespace Domain.Auditing;

/// <summary>A changed field. The values are JSON.</summary>
public sealed record AuditFieldChange(string FieldName, string? OldValue, string? NewValue);
