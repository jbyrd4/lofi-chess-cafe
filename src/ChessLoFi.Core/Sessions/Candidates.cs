// What the session builder needs to know about each game and track, loaded from the library.
// Kept free of the database so the builder can be tested with plain lists.

namespace ChessLoFi.Core.Sessions;

public record GameCandidate(int Id, int Plies, string Label, DateTime? LastUsed = null);

public record TrackCandidate(
    int Id,
    string Title,
    string? Artist,
    double DurationSeconds,
    double LoudnessLufs,
    int? Energy = null,
    DateTime? LastPlayed = null);
