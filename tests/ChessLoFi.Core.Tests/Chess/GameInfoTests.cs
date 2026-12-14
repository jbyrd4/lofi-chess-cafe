using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Tests.Chess;

public class GameInfoTests
{
    [Theory]
    [InlineData("1851.06.21", 1851, 6, 21)]
    [InlineData("1851.??.??", 1851, null, null)]
    [InlineData("1851", 1851, null, null)]
    [InlineData("1999.01.??", 1999, 1, null)]
    public void Reads_partial_dates(string text, int year, int? month, int? day)
    {
        Assert.Equal(new PartialDate(year, month, day), PartialDate.Parse(text));
    }

    [Theory]
    [InlineData("????.??.??")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_dates_are_null(string? text)
    {
        Assert.Null(PartialDate.Parse(text));
    }

    [Fact]
    public void Maps_tags_and_drops_unknown_values()
    {
        PgnGame game = Assert.Single(PgnReader.ReadString("""
            [Event "Casual game"]
            [Site "?"]
            [Date "1851.06.21"]
            [White "Anderssen, Adolf"]
            [Black "Kieseritzky, Lionel"]
            [WhiteElo "?"]
            [BlackElo "2300"]
            [ECO "C33"]
            [Description "The Immortal Game"]
            1. e4 1-0
            """));

        GameInfo info = GameInfo.FromPgn(game);

        Assert.Equal("Anderssen, Adolf", info.White);
        Assert.Null(info.Site);
        Assert.Null(info.WhiteElo);
        Assert.Equal(2300, info.BlackElo);
        Assert.Equal(1851, info.Date?.Year);
        Assert.Equal("1-0", info.Result);
        Assert.Equal("C33", info.Eco);
        Assert.Equal("The Immortal Game", info.Description);
    }
}
