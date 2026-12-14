namespace ChessLoFi.Data.Entities;

/// <summary>A free tag such as "brilliancy", "queen sacrifice", "world championship", "miniature".</summary>
public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<GameTag> Games { get; set; } = new();
}

public class GameTag
{
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
