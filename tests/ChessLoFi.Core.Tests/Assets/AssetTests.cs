using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests.Assets;

public class LicensePolicyTests
{
    private static LicenseRecord Record(string license, string ai = "human", bool placeholder = false) =>
        new() { License = license, AiStatus = ai, IsPlaceholder = placeholder };

    [Theory]
    [InlineData("MIT")]
    [InlineData("Apache 2.0")]
    [InlineData("CC0")]
    [InlineData("CC BY 4.0")]
    [InlineData("cc-by-sa-4.0")]
    public void Permissive_licenses_are_publishable(string license)
    {
        var verdict = LicensePolicy.Check(Record(license));
        Assert.True(verdict.CanUse);
        Assert.True(verdict.CanPublish);
    }

    [Theory]
    [InlineData("CC BY-NC-SA 4.0")]
    [InlineData("CC BY-ND 4.0")]
    [InlineData("AGPLv3+")]
    [InlineData("freeware")]
    [InlineData("")]
    public void Restrictive_or_unclear_licenses_are_refused(string license)
    {
        Assert.False(LicensePolicy.Check(Record(license)).CanUse);
    }

    [Fact]
    public void Missing_license_is_refused()
    {
        Assert.False(LicensePolicy.Check(null).CanUse);
    }

    [Fact]
    public void Ai_made_is_refused_and_unknown_is_blocked_from_publishing()
    {
        Assert.False(LicensePolicy.Check(Record("MIT", ai: "ai")).CanUse);

        var unknown = LicensePolicy.Check(Record("MIT", ai: "unknown"));
        Assert.True(unknown.CanUse);
        Assert.False(unknown.CanPublish);
    }

    [Fact]
    public void Placeholder_is_usable_but_not_publishable()
    {
        var verdict = LicensePolicy.Check(Record("CC0", placeholder: true));
        Assert.True(verdict.CanUse);
        Assert.False(verdict.CanPublish);
    }
}

public class PieceSetTests
{
    private static void WriteSet(string folder, string license = "MIT", string ai = "human", bool skipOne = false)
    {
        Directory.CreateDirectory(folder);
        foreach (string code in PieceSet.PieceCodes.Skip(skipOne ? 1 : 0))
            File.WriteAllBytes(Path.Combine(folder, code + ".png"), [0x89, 0x50]);
        File.WriteAllText(Path.Combine(folder, "license.json"),
            $$"""{ "source": "test", "license": "{{license}}", "aiStatus": "{{ai}}" }""");
    }

    [Fact]
    public void Loads_a_complete_set()
    {
        using var temp = new TempFolder();
        WriteSet(Path.Combine(temp.Path, "wood"));

        var (set, problem) = PieceSet.Load(Path.Combine(temp.Path, "wood"));

        Assert.Null(problem);
        Assert.Equal("wood", set!.Name);
        Assert.EndsWith("bN.png", set.ImageFile(new Piece(PieceType.Knight, PieceColor.Black)));
    }

    [Fact]
    public void Refuses_incomplete_and_non_commercial_sets()
    {
        using var temp = new TempFolder();
        WriteSet(Path.Combine(temp.Path, "a-missing"), skipOne: true);
        WriteSet(Path.Combine(temp.Path, "b-nc"), license: "CC BY-NC-SA 4.0");
        WriteSet(Path.Combine(temp.Path, "c-good"));

        var (sets, problems) = PieceSet.LoadAll(temp.Path);

        Assert.Equal("c-good", Assert.Single(sets).Name);
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.Contains("missing wK"));
        Assert.Contains(problems, p => p.Contains("non-commercial"));
    }

    [Fact]
    public void Built_in_sets_are_complete_and_licensed()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Pieces");
        var (sets, problems) = PieceSet.LoadAll(folder);

        Assert.Empty(problems);
        Assert.Equal(["chessnut", "fantasy"], sets.Select(s => s.Name));
        Assert.All(sets, s => Assert.True(s.Verdict.CanPublish, s.Verdict.Reason));
        Assert.All(sets, s => Assert.False(string.IsNullOrEmpty(s.License.Attribution)));
    }
}

public class BoardThemeTests
{
    [Fact]
    public void Three_default_schemes_are_written_once()
    {
        using var temp = new TempFolder();
        BoardTheme.EnsureDefaults(temp.Path);

        File.WriteAllText(Path.Combine(temp.Path, "classic-green.json"), """{ "lightSquare": "#FFFFFF" }""");
        BoardTheme.EnsureDefaults(temp.Path); // must not overwrite the edit

        var (themes, problems) = BoardTheme.LoadAll(temp.Path);
        Assert.Empty(problems);
        Assert.Equal(["brown-wood", "classic-green", "night-neon"], themes.Select(t => t.Name));
        Assert.Equal("#FFFFFF", themes[1].LightSquare);
        Assert.Equal("#769656", themes[1].DarkSquare); // missing values keep defaults
    }
}
