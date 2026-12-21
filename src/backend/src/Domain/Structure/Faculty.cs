namespace Domain.Structure;

public sealed class Faculty : OrganizationalUnit
{
    private Faculty(UnitDetails details, string deanName, DateTime utcNow)
        : base(details, utcNow)
    {
        DeanName = deanName;
    }

    // For EF Core
    private Faculty()
    {
    }

    public string DeanName { get; private set; }

    public static Faculty Create(UnitDetails details, string deanName, DateTime utcNow) =>
        new(details, deanName, utcNow);
}
