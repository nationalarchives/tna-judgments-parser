#nullable enable

using System.Linq;

using DocumentFormat.OpenXml.Wordprocessing;

using Moq;

using Shouldly;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

using Xunit;

namespace test.parsers.common.enrich;

public class TestRestrictionsEnricher : ParserTestBase
{
    private const string TranscriptWarning =
        "If this Transcript is to be reported or published, there is a requirement to ensure that no reporting restriction will be breached.";

    private const string ReportingRestrictionsWarning =
        "WARNING: reporting restrictions may apply to the contents transcribed in this document, particularly if the case concerned a sexual offence.";

    private static readonly RestrictionsEnricher RestrictionsEnricher = new();

    private static WLine CourtOrderLine(string text)
    {
        var template = new WLine(null,
            new Paragraph
            {
                ParagraphProperties = new ParagraphProperties { ParagraphStyleId = new ParagraphStyleId { Val = "CourtOrder" } }
            });
        return new WLine(template, [new WText(text, null)]);
    }

    [Fact]
    public void Enrich_NoBlocks_ReturnsInputUnchanged()
    {
        IBlock[] input = [];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_NoRestrictions_ReturnsInputUnchanged()
    {
        IBlock[] input = [TextLine("Neutral Citation Number: [2024] EWHC 1 (KB)"), TextLine("Case No: KB-2024-000001")];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Theory]
    [InlineData(TranscriptWarning)]
    [InlineData(ReportingRestrictionsWarning)]
    public void Enrich_WarningAsFirstLine_WrapsItInRestriction(string text)
    {
        var warning = TextLine(text);
        var following = TextLine("Case No: KB-2024-000001");

        var result = RestrictionsEnricher.Enrich([warning, following]).ToArray();

        result.Length.ShouldBe(2);
        result[0].ShouldBeOfType<WRestriction>().NormalizedContent.ShouldBe(text);
        result[1].ShouldBeSameAs(following);
    }

    [Theory]
    [InlineData(TranscriptWarning)]
    [InlineData(ReportingRestrictionsWarning)]
    public void Enrich_WarningAfterOtherLines_WrapsItInRestriction(string text)
    {
        var preceding = TextLine("Case No: KB-2024-000001");
        var warning = TextLine(text);

        var result = RestrictionsEnricher.Enrich([preceding, warning]).ToArray();

        result.Length.ShouldBe(2);
        result[0].ShouldBeSameAs(preceding);
        result[1].ShouldBeOfType<WRestriction>().NormalizedContent.ShouldBe(text);
    }

    [Fact]
    public void Enrich_WarningSplitAcrossRuns_WrapsItInRestriction()
    {
        var warning = TextLine("WARNING: reporting restrictions may apply ",
            "to the contents transcribed in this document");

        var result = RestrictionsEnricher.Enrich([warning]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Theory]
    [InlineData("IN CONFIDENCE")]
    [InlineData("IN ", "CONFIDENCE")]
    [InlineData("This Judgment was delivered in private. The judge has given leave for this version to be published.")]
    [InlineData("This Judgment was delivered ", "in private. The judge has given leave for this version to be published.")]
    [InlineData("Reporting Restrictions Apply")]
    [InlineData("REPORTING RESTRICTIONS APPLY")]
    [InlineData("reporting restrictions apply to this case")]
    public void Enrich_TopRestrictionTextAsFirstLine_WrapsItInRestriction(params string[] runs)
    {
        var restriction = TextLine(runs);
        var following = TextLine("Case No: KB-2024-000001");

        var result = RestrictionsEnricher.Enrich([restriction, following]).ToArray();

        result.Length.ShouldBe(2);
        result[0].ShouldBeOfType<WRestriction>().NormalizedContent.ShouldBe(string.Concat(runs));
        result[1].ShouldBeSameAs(following);
    }

    [Theory]
    [InlineData("IN CONFIDENCE")]
    [InlineData("IN ", "CONFIDENCE")]
    [InlineData("This Judgment was delivered in private. The judge has given leave for this version to be published.")]
    [InlineData("This Judgment was delivered ", "in private. The judge has given leave for this version to be published.")]
    public void Enrich_TopRestrictionTextAfterOtherLine_LeavesItUnchanged(params string[] runs)
    {
        IBlock[] input = [TextLine("Case No: KB-2024-000001"), TextLine(runs)];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_ConsecutiveTopRestrictions_WrapsEachInRestriction()
    {
        var inConfidence = TextLine("IN CONFIDENCE");
        var courtOrder = CourtOrderLine("No person may publish the name of the child.");
        var redLine = ColouredLine("Anonymity order in force.", "red");
        var following = TextLine("Case No: KB-2024-000001");

        var result = RestrictionsEnricher.Enrich([inConfidence, courtOrder, redLine, following]).ToArray();

        result.Length.ShouldBe(4);
        result[0].ShouldBeOfType<WRestriction>();
        result[1].ShouldBeOfType<WRestriction>();
        result[2].ShouldBeOfType<WRestriction>();
        result[3].ShouldBeSameAs(following);
    }

    [Fact]
    public void Enrich_WarningBeforeTopRestriction_WrapsBothInRestriction()
    {
        var warning = TextLine(ReportingRestrictionsWarning);
        var inConfidence = TextLine("IN CONFIDENCE");

        var result = RestrictionsEnricher.Enrich([warning, inConfidence]).ToArray();

        result.Length.ShouldBe(2);
        result[0].ShouldBeOfType<WRestriction>();
        result[1].ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_CourtOrderStyleAsFirstLine_WrapsItInRestriction()
    {
        var courtOrder = CourtOrderLine("No person may publish the name of the child.");

        var result = RestrictionsEnricher.Enrich([courtOrder]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>()
              .NormalizedContent.ShouldBe("No person may publish the name of the child.");
    }

    [Fact]
    public void Enrich_CourtOrderStyleAfterOtherLine_LeavesItUnchanged()
    {
        IBlock[] input =
            [TextLine("Case No: KB-2024-000001"), CourtOrderLine("No person may publish the name of the child.")];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("RED")]
    [InlineData("ff0000")]
    [InlineData("c00000")]
    [InlineData("FF0000")]
    [InlineData("#FF0000")]
    public void Enrich_SingleRedRunAsFirstLine_WrapsItInRestriction(string colour)
    {
        var redLine = ColouredLine("Anonymity order in force.", colour);

        var result = RestrictionsEnricher.Enrich([redLine]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Theory]
    [InlineData("auto")]
    [InlineData("000000")]
    [InlineData("0000ff")]
    [InlineData("ff0001")]
    [InlineData("0f0000")]
    [InlineData("")]
    public void Enrich_SingleNonRedRunAsFirstLine_LeavesItUnchanged(string colour)
    {
        IBlock[] input = [ColouredLine("Anonymity order in force.", colour)];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Theory]
    [InlineData]
    [InlineData(" ", "\t")]
    public void Enrich_BlankFirstLine_LeavesItUnchanged(params string[] runs)
    {
        IBlock[] input = [TextLine(runs)];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_AllRunsRedAsFirstLine_WrapsItInRestriction()
    {
        var redLine = new WLine(LineTemplate, [ColouredText("Anonymity order ", "red"), ColouredText("in force.", "red")]);

        var result = RestrictionsEnricher.Enrich([redLine]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_RedRunsSeparatedByUncolouredWhitespaceAsFirstLine_WrapsItInRestriction()
    {
        var redLine = new WLine(LineTemplate,
            [ColouredText("Anonymity order", "red"), new WText(" ", null), ColouredText("in force.", "red")]);

        var result = RestrictionsEnricher.Enrich([redLine]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_RedRunsSeparatedByTabAsFirstLine_WrapsItInRestriction()
    {
        var redLine = new WLine(LineTemplate,
            [ColouredText("Anonymity order", "red"), Tab(), ColouredText("in force.", "red")]);

        var result = RestrictionsEnricher.Enrich([redLine]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_RedRunAfterImageAsFirstLine_WrapsItInRestriction()
    {
        var redLine = new WLine(LineTemplate,
            [Mock.Of<IImageRef>(), ColouredText("Anonymity order in force.", "red")]);

        var result = RestrictionsEnricher.Enrich([redLine]).ToArray();

        result.ShouldHaveSingleItem().ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_RedRunAmongOtherRunsAsFirstLine_LeavesItUnchanged()
    {
        IBlock[] input =
            [new WLine(LineTemplate, [ColouredText("Anonymity order ", "red"), new WText("in force.", null)])];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_SingleRedRunAfterOtherLine_LeavesItUnchanged()
    {
        IBlock[] input = [TextLine("Case No: KB-2024-000001"), ColouredLine("Anonymity order in force.", "red")];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_TableWithWarningInFirstCell_WrapsFirstLineOfFirstCellInRestriction()
    {
        var table = TableOf([
            RowOf([CellOf(ReportingRestrictionsWarning, "Second line of first cell"), CellOf("Second cell")]),
            RowOf("Second row")
        ]);

        var result = RestrictionsEnricher.Enrich([table]).ToArray();

        var enriched = result.ShouldHaveSingleItem().ShouldBeOfType<WTable>();
        enriched.TypedRows.Count.ShouldBe(2);

        var firstRowCells = enriched.TypedRows[0].TypedCells.ToArray();
        firstRowCells.Length.ShouldBe(2);

        var firstCellContents = firstRowCells[0].Contents.ToArray();
        firstCellContents.Length.ShouldBe(2);
        firstCellContents[0].ShouldBeOfType<WRestriction>().NormalizedContent.ShouldBe(ReportingRestrictionsWarning);
        firstCellContents[1].ShouldBeSameAs(table.TypedRows[0].TypedCells[0].Contents.ElementAt(1));

        firstRowCells[1].Contents.ShouldHaveSingleItem()
                        .ShouldBeSameAs(table.TypedRows[0].TypedCells[1].Contents.Single());
        enriched.TypedRows[1].TypedCells.ShouldHaveSingleItem().Contents.ShouldHaveSingleItem()
                .ShouldBeSameAs(table.TypedRows[1].TypedCells.Single().Contents.Single());
    }

    [Fact]
    public void Enrich_TableWithWarningOutsideFirstCell_LeavesItUnchanged()
    {
        IBlock[] input = [TableOf([RowOf("Case No: KB-2024-000001", ReportingRestrictionsWarning)])];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }

    [Fact]
    public void Enrich_TopRestrictionAfterTableWithWarning_WrapsItInRestriction()
    {
        var table = TableOf([RowOf(ReportingRestrictionsWarning)]);
        var inConfidence = TextLine("IN CONFIDENCE");

        var result = RestrictionsEnricher.Enrich([table, inConfidence]).ToArray();

        result.Length.ShouldBe(2);
        result[0].ShouldBeOfType<WTable>();
        result[1].ShouldBeOfType<WRestriction>();
    }

    [Fact]
    public void Enrich_TopRestrictionAfterTableWithoutWarning_LeavesItUnchanged()
    {
        IBlock[] input = [TableOf([RowOf("Case No: KB-2024-000001")]), TextLine("IN CONFIDENCE")];

        var result = RestrictionsEnricher.Enrich(input);

        result.ShouldBeSameAs(input);
    }
}
