using SharedKernel;

namespace Domain.Structure;

public abstract class OrganizationalUnit : Entity<Guid>
{
    protected OrganizationalUnit(UnitDetails details, DateTime utcNow)
        : base(Guid.CreateVersion7())
    {
        Code = details.Code;
        NameUa = details.NameUa;
        NameEn = details.NameEn;
        ShortName = details.ShortName;
        IsActive = true;
        CreatedAt = utcNow;
    }

    // For EF Core
    protected OrganizationalUnit()
    {
    }

    public string Code { get; private set; }
    public string NameUa { get; private set; }
    public string NameEn { get; private set; }
    public string ShortName { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
