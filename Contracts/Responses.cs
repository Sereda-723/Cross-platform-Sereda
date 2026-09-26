namespace ArmWrestlingSereda.Contracts;

public sealed record AthleteResponse(
    int Id, string? Name, string? Country, int Age, double Weight,
    int Wins, string? PreferredArm, string WeightCategory);

public sealed record TournamentResponse(
    int Id, string Name, string City, DateTime StartsAtUtc, bool RegistrationOpen);

public sealed record ParticipationResponse(
    int Id, int ArmwrestlerId, string? AthleteName,
    int TournamentId, string TournamentName, int? Place);
