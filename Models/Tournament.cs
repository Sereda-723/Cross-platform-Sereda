using System.ComponentModel.DataAnnotations;

namespace ArmWrestlingSereda.Models;

public class Tournament
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string City { get; set; } = string.Empty;

    public DateTime StartsAtUtc { get; set; }

    public ICollection<Participation> Participations { get; set; } = new List<Participation>();

    public bool IsRegistrationOpen(DateTime nowUtc) => StartsAtUtc > nowUtc;
}
