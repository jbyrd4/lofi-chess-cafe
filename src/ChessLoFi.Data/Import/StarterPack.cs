// Loads the 50-game starter pack into an empty library, so there is something to play on day one.


namespace ChessLoFi.Data.Import;

public static class StarterPack
{
    public const string FileName = "starter-games.pgn";
    public const string Source = "Lofi Chess Café starter pack";
    public const string License = "Public domain (game moves are facts)";

    /// <summary>Imports the pack if the library has no games yet. Returns null if nothing was done.</summary>
    public static ImportReport? ImportIfLibraryIsEmpty(LibraryDbContext db, string starterPackPath)
    {
        if (db.Games.Any() || !File.Exists(starterPackPath))
            return null;

        return new PgnImporter(db).ImportFile(starterPackPath, Source, License);
    }
}
