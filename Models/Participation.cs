namespace ArmWrestlingSereda.Models;

public class Participation
{
    public int Id { get; set; }
    public int ArmwrestlerId { get; set; }
    public Armwrestler Armwrestler { get; set; } = null!;
    public int TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public int? Place { get; private set; }

    public void RecordPlace(int? place)
    {
        if (place is < 1)
            throw new ArgumentOutOfRangeException(nameof(place), "Место должно быть положительным.");

        Place = place;
    }
}
