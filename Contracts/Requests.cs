using System.ComponentModel.DataAnnotations;

namespace ArmWrestlingSereda.Contracts;

public sealed class AthleteRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Country { get; set; } = string.Empty;

    [Range(1, 120)]
    public int Age { get; set; }

    [Range(0.01, 1000)]
    public double Weight { get; set; }

    [Range(0, int.MaxValue)]
    public int Wins { get; set; }

    [Required, RegularExpression("^(Left|Right|Both)$")]
    public string PreferredArm { get; set; } = string.Empty;
}

public sealed class TournamentRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string City { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }
}

public sealed class ParticipationRequest
{
    [Range(1, int.MaxValue)]
    public int ArmwrestlerId { get; set; }

    [Range(1, int.MaxValue)]
    public int TournamentId { get; set; }

    [Range(1, int.MaxValue)]
    public int? Place { get; set; }
}

public sealed class PlaceRequest
{
    [Range(1, int.MaxValue)]
    public int? Place { get; set; }
}
