// One line in the Music tab's track list.

namespace ChessLoFi.App.Control;

public record TrackRow(int Id, string Title, string Artist, string Style, string Length, string Loudness,
                       string License, string AiStatus, string ContentIdRisk, string Credit);

public record BackgroundChoice(int? Id, string Label)
{
    public override string ToString() => Label;
}
