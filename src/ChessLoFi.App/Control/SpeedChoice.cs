// The speeds offered in the Play panel. The acceptance tests for phase 2 use the first three.

namespace ChessLoFi.App.Control;

public record SpeedChoice(string Label, double SecondsPerMove)
{
    public static List<SpeedChoice> Standard(double fromSettings)
    {
        var choices = new List<SpeedChoice>
        {
            new("1 move every 30 s", 30),
            new("1 move every 2 s", 2),
            new("10 moves a second", 0.1),
            new("1 move every 5 s", 5),
            new("1 move a second", 1),
            new("4 moves a second", 0.25),
        };
        if (!choices.Any(c => Math.Abs(c.SecondsPerMove - fromSettings) < 1e-9))
            choices.Insert(0, new SpeedChoice($"From settings ({fromSettings:0.###} s per move)", fromSettings));
        return choices;
    }

    public override string ToString() => Label;
}
