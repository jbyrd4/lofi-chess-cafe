namespace ChessLoFi.Data.Entities;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>"match", "round robin", "swiss", "online", "simul" or "casual", when known.</summary>
    public string? Type { get; set; }

    public string? City { get; set; }
    public string? Country { get; set; }
    public int? StartYear { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public List<Game> Games { get; set; } = new();
}
