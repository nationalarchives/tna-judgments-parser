#nullable enable

using Moq;

using Shouldly;

using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.NationalArchives.CaseLaw.PressSummaries;
using UK.Gov.NationalArchives.Enrichment;

using Xunit;

using PS = UK.Gov.NationalArchives.CaseLaw.PressSummaries;

namespace test.parsers.optimized.ps;

public class TestPressSummaryEnricher : ParserTestBase
{
    private readonly Mock<ICaseLawRef> mockCaseLawRef = new();
    private readonly IPressSummaryEnricher enricher;

    public TestPressSummaryEnricher()
    {
        enricher = new PS.Enricher(mockCaseLawRef.Object);
    }

    [Fact]
    public void EnrichOnAppealFrom_OnAppealFromLine_ReturnsLineLinkedByCaseLawRef()
    {
        var line = TextLine("On appeal from [2020] EWCA Civ 123");
        var linked = TextLine("linked");
        mockCaseLawRef.Setup(r => r.Enrich(line, It.IsAny<string>())).Returns(linked);

        var result = enricher.EnrichOnAppealFrom(line);

        result.ShouldBeSameAs(linked);
    }

    [Fact]
    public void EnrichOnAppealFrom_OtherLine_ReturnsSameLineWithoutLinking()
    {
        var line = TextLine("Justices: Lord Smith");

        var result = enricher.EnrichOnAppealFrom(line);

        result.ShouldBeSameAs(line);
        mockCaseLawRef.VerifyNoOtherCalls();
    }
}
