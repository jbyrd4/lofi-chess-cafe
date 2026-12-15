// Reads PGN files one game at a time, so files of many gigabytes never have to fit in memory.
//
// What it keeps: the tag pairs ([White "Anderssen, Adolf"]), the main line of moves, the
// result, and "!"/"?" marks as optional display hints. What it throws away: comments { },
// ; comments, variations ( ), and numeric annotation glyphs ($1). Annotations can carry
// copyright, so they never reach the library.
//
// The reader does not check that moves are legal; GameReplay does that.

using System.Text;
using System.Text.RegularExpressions;

namespace ChessLoFi.Core.Chess;

public class PgnGame
{
    /// <summary>Tag pairs in file order. Names are case-sensitive, as PGN defines them.</summary>
    public Dictionary<string, string> Tags { get; } = new();

    /// <summary>Main-line moves in SAN, with "!" and "?" removed.</summary>
    public List<string> Moves { get; } = new();

    /// <summary>"!", "!!", "?", "?!" and so on, by move index (0 = White's first move).</summary>
    public Dictionary<int, string> MoveHints { get; } = new();

    /// <summary>"1-0", "0-1", "1/2-1/2" or "*", from the end of the movetext. Null if missing.</summary>
    public string? Result { get; set; }

    /// <summary>Line in the file where the game starts, for error messages.</summary>
    public int LineNumber { get; set; }

    /// <summary>Problems found while reading, such as a missing result (a truncated game).</summary>
    public List<string> Problems { get; } = new();

    public string? Tag(string name) => Tags.TryGetValue(name, out string? value) ? value : null;
}

public static partial class PgnReader
{
    private static readonly HashSet<string> ResultTokens = ["1-0", "0-1", "1/2-1/2", "*"];

    [GeneratedRegex("""^\[\s*(?<name>[A-Za-z0-9_]+)\s+"(?<value>(?:[^"\\]|\\.)*)"\s*\]\s*$""")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"^(?<san>.*?)(?<hint>[!?]+)$")]
    private static partial Regex HintPattern();

    public static IEnumerable<PgnGame> ReadFile(string path)
    {
        using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        foreach (PgnGame game in Read(reader))
            yield return game;
    }

    public static IEnumerable<PgnGame> ReadString(string pgn) => Read(new StringReader(pgn));

    public static IEnumerable<PgnGame> Read(TextReader reader)
    {
        PgnGame? game = null;
        var movetext = new StringBuilder();
        bool insideBraceComment = false;
        int lineNumber = 0;

        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            lineNumber++;

            // "%" at the start of a line is PGN's escape mechanism: ignore the whole line.
            if (!insideBraceComment && line.StartsWith('%'))
                continue;

            bool isTagLine = !insideBraceComment && line.TrimStart().StartsWith('[');

            if (isTagLine)
            {
                // Tags after moves mean the next game has started.
                if (game != null && movetext.Length > 0)
                {
                    if (Finish(game, movetext.ToString()) is PgnGame finished)
                        yield return finished;
                    game = null;
                    movetext.Clear();
                }

                game ??= new PgnGame { LineNumber = lineNumber };
                Match tag = TagPattern().Match(line.Trim());
                if (tag.Success)
                    game.Tags[tag.Groups["name"].Value] = Unescape(tag.Groups["value"].Value);
                else
                    game.Problems.Add($"Line {lineNumber}: unreadable tag {line.Trim()}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(line) && !insideBraceComment)
                continue;

            game ??= new PgnGame { LineNumber = lineNumber };
            movetext.AppendLine(line);
            insideBraceComment = EndsInsideBraceComment(line, insideBraceComment);
        }

        if (game != null && Finish(game, movetext.ToString()) is PgnGame last)
            yield return last;
    }

    // Tracks whether a { comment } is still open at the end of a line, so a "[" at the
    // start of a later line inside the comment isn't mistaken for a new game.
    private static bool EndsInsideBraceComment(string line, bool inside)
    {
        foreach (char c in line)
        {
            if (inside)
            {
                if (c == '}')
                    inside = false;
            }
            else if (c == '{')
            {
                inside = true;
            }
            else if (c == ';')
            {
                break; // the rest of the line is a comment
            }
        }
        return inside;
    }

    // Returns null for text with no tags and no moves, such as comments at the top of a file.
    private static PgnGame? Finish(PgnGame game, string movetext)
    {
        foreach (string token in Tokenize(movetext))
        {
            if (ResultTokens.Contains(token))
            {
                game.Result = token;
                break; // anything after the result belongs to no game
            }

            Match hint = HintPattern().Match(token);
            if (hint.Success && hint.Groups["san"].Length > 0)
            {
                game.MoveHints[game.Moves.Count] = hint.Groups["hint"].Value;
                game.Moves.Add(hint.Groups["san"].Value);
            }
            else if (hint.Success && game.Moves.Count > 0)
            {
                // A mark written apart from its move: "e4 !"
                game.MoveHints[game.Moves.Count - 1] = hint.Groups["hint"].Value;
            }
            else
            {
                game.Moves.Add(token);
            }
        }

        if (game.Tags.Count == 0 && game.Moves.Count == 0 && game.Result == null)
            return null;

        if (game.Result == null)
            game.Problems.Add("No result at the end of the moves (the game may be cut off)");

        return game;
    }

    // Splits movetext into move tokens, skipping comments, variations, NAGs and move numbers.
    private static IEnumerable<string> Tokenize(string movetext)
    {
        var token = new StringBuilder();
        int variationDepth = 0;
        int i = 0;

        while (i < movetext.Length)
        {
            char c = movetext[i];

            if (c == '{')
            {
                int end = movetext.IndexOf('}', i);
                i = end < 0 ? movetext.Length : end + 1;
                continue;
            }
            if (c == ';')
            {
                int end = movetext.IndexOf('\n', i);
                i = end < 0 ? movetext.Length : end + 1;
                continue;
            }
            if (c == '(')
            {
                variationDepth++;
                i++;
                continue;
            }
            if (c == ')')
            {
                if (variationDepth > 0)
                    variationDepth--;
                i++;
                continue;
            }

            if (char.IsWhiteSpace(c) || variationDepth > 0)
            {
                if (variationDepth == 0 && FlushToken(token) is string word)
                    yield return word;
                if (variationDepth > 0)
                    token.Clear();
                i++;
                continue;
            }

            token.Append(c);
            i++;

            // Move numbers can be glued to the move: "1.e4" or "12...Nf6".
            if (c == '.' && FlushToken(token) is string glued)
                yield return glued;
        }

        if (variationDepth == 0 && FlushToken(token) is string last)
            yield return last;
    }

    // Returns the token if it is a move, mark or result; null for move numbers and NAGs.
    private static string? FlushToken(StringBuilder token)
    {
        string text = token.ToString();
        token.Clear();

        if (text.Length == 0 || text.StartsWith('$'))
            return null;
        if (ResultTokens.Contains(text))
            return text;
        if (text.EndsWith('.'))
            return null; // "12." or "12..."
        return text;
    }

    private static string Unescape(string value) => value.Replace("\\\"", "\"").Replace("\\\\", "\\");
}
