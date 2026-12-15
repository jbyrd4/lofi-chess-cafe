// Reads an audio file's length and loudness. The real one uses NAudio (ChessLoFi.Audio,
// Windows only); tests use a simple WAV reader, so the importer can be tested anywhere.

namespace ChessLoFi.Core.Music;

/// <param name="LoudnessLufs">Integrated loudness as the player will play it (mono counted as on both speakers).</param>
public record AudioAnalysis(double DurationSeconds, double LoudnessLufs, int SampleRate, int Channels);

public interface IAudioAnalyzer
{
    /// <exception cref="InvalidDataException">The file isn't audio the app can play.</exception>
    AudioAnalysis Analyze(string path);
}
