// Everything the Stage needs to play one game: the card text, every position, and the moves.
// Built from a library game by replaying its moves, so the Stage never trusts stored text blindly.

using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Playback;
using ChessLoFi.Data.Entities;

namespace ChessLoFi.App.Stage;

public class StageGame
{
    private StageGame(GameInfo info, ReplayResult replay)
    {
        Info = info;
        Card = GameCardText.Build(info);
        Replay = replay;
    }

    public GameInfo Info { get; }
    public GameCardText Card { get; }
    public ReplayResult Replay { get; }

    public int PlyCount => Replay.Moves.Count;

    public static StageGame FromLibrary(Game game)
    {
        var info = new GameInfo
        {
            White = game.White.Name,
            Black = game.Black.Name,
            WhiteElo = game.WhiteElo,
            BlackElo = game.BlackElo,
            Event = game.Event?.Name,
            Site = game.Site,
            Date = game.Year is int year ? new PartialDate(year, game.Month, game.Day) : null,
            Result = game.Result,
            Description = game.Description,
            StartFen = game.StartFen,
        };

        Board start = game.StartFen == null ? Board.Start : Board.FromFen(game.StartFen);
        string[] moves = game.Moves.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        ReplayResult replay = GameReplay.Replay(start, moves);
        if (!replay.IsLegal)
            throw new InvalidOperationException($"Stored game {game.Id} does not replay: {replay.Error}");

        return new StageGame(info, replay);
    }
}
