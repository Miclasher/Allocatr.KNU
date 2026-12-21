namespace Domain.Structure;

public sealed record ProgramDetails(
    string Code,
    string Name,
    string SpecialtyCode,
    DegreeLevel DegreeLevel,
    int DurationYears);
