namespace Domain.Auditing;

public enum AuditAction
{
    Create,
    Update,
    Delete,
    Login,
    Logout,
    StatusChange,
    RoleGranted,
    RoleRevoked,
    ManualCorrection,
    DocumentExport,
    ExportData
}
