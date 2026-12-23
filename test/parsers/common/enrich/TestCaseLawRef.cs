#nullable enable

using System;
using System.Linq;

using DocumentFormat.OpenXml.Wordprocessing;

using Moq;

using Shouldly;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.NationalArchives.Enrichment;

using Xunit;

namespace test.parsers.common.enrich;

public class TestCaseLawRef : ParserTestBase
{
    private const string OnAppealFromPattern = @"On\s+appeal\s+from:\s+(\[\d{4}\]\s+EWCA\s+(Civ|Crim)\s+\d+)$";
    private const string LinkedEwfcPattern = @"(\[\d{4}\]\s+EWFC\s+\d+(\s+\(B\))?)\.?$";

    private readonly Mock<ICitations> mockCitations = new();
    private readonly CaseLawRef caseLawRef;

    public TestCaseLawRef()
    {
        caseLawRef = new CaseLawRef(mockCitations.Object);
    }

    [Theory]
    [InlineData("[2020] EWCA Civ 123", "ewca/civ/2020/123")]
    [InlineData("[2020] EWCA Crim 45", "ewca/crim/2020/45")]
    [InlineData("[2023] EWFC 194", "ewfc/2023/194")]
    [InlineData("[2023] EWFC 194 (B)", "ewfc/b/2023/194")]
    public void MakeUriComponent_EwcaOrEwfcNcn_ReturnsUriComponent(string normalizedNcn, string expected)
    {
        CaseLawRef.MakeUriComponent(normalizedNcn).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] UKSC 1")]
    [InlineData("[2020] EWHC 123 (Ch)")]
    [InlineData("[2020] EWCOP 12")]
    [InlineData("[2020] EWFC 12 (T1)")]
    [InlineData("[2020] ewca civ 123")]
    public void MakeUriComponent_OtherNcn_Throws(string normalizedNcn)
    {
        Should.Throw<ArgumentException>(() => CaseLawRef.MakeUriComponent(normalizedNcn));
    }

    [Theory]
    [InlineData("On appeal from: [2020] EWCA Civ 0123", OnAppealFromPattern, "[2020] EWCA Civ 0123",
        "[2020] EWCA Civ 123", "https://caselaw.nationalarchives.gov.uk/ewca/civ/2020/123")]
    [InlineData("On appeal from:\u00A0[2020]\u00A0EWCA\u00A0Crim\u00A045", OnAppealFromPattern,
        "[2020]\u00A0EWCA\u00A0Crim\u00A045", "[2020] EWCA Crim 45", "https://caselaw.nationalarchives.gov.uk/ewca/crim/2020/45")]
    [InlineData("linked with [2023] EWFC 194 (B)", LinkedEwfcPattern, "[2023] EWFC 194 (B)",
        "[2023] EWFC 194 (B)", "https://caselaw.nationalarchives.gov.uk/ewfc/b/2023/194")]
    [InlineData("ON APPEAL FROM: [2020] ewca civ 123", OnAppealFromPattern, "[2020] ewca civ 123",
        "[2020] EWCA Civ 123", "https://caselaw.nationalarchives.gov.uk/ewca/civ/2020/123")]
    [InlineData("On  appeal from:  [2020]  EWCA  Civ  123", OnAppealFromPattern, "[2020]  EWCA  Civ  123",
        "[2020] EWCA Civ 123", "https://caselaw.nationalarchives.gov.uk/ewca/civ/2020/123")]
    [InlineData("linked with [2023] ewfc 194  (b)", LinkedEwfcPattern, "[2023] ewfc 194  (b)",
        "[2023] EWFC 194 (B)", "https://caselaw.nationalarchives.gov.uk/ewfc/b/2023/194")]
    public void Enrich_MatchingNcn_MakesCaseRefWithCanonicalCiteAndHref(string text, string pattern,
        string expectedText, string expectedCanonical, string expectedHref)
    {
        mockCitations.Setup(c => c.Normalize(expectedText)).Returns(expectedCanonical);
        IInline[] input = [new WText(text, BoldStyling)];

        var result = caseLawRef.Enrich(input, pattern);

        var wRef = result.Last().ShouldBeOfType<WRef>();
        wRef.Text.ShouldBe(expectedText);
        wRef.Canonical.ShouldBe(expectedCanonical);
        wRef.Href.ShouldBe(expectedHref);
        wRef.IsNeutral.ShouldBe(true);
        wRef.Type.ShouldBe(RefType.Case);
    }

    [Fact]
    public void Enrich_LineWithoutMatch_ReturnsSameLine()
    {
        var line = TextLine("On appeal from: [2020] NICA 12");

        var result = caseLawRef.Enrich(line, OnAppealFromPattern);

        result.ShouldBeSameAs(line);
    }

    [Fact]
    public void Enrich_NcnSpanningNonTextInline_ReturnsSameInlines()
    {
        IInline[] input =
        [
            new WText("On appeal from: [2020]", BoldStyling), new WTab(new TabChar()),
            new WText("EWCA Civ 123", BoldStyling)
        ];

        var result = caseLawRef.Enrich(input, OnAppealFromPattern);

        result.ShouldBeSameAs(input);
        mockCitations.VerifyNoOtherCalls();
    }

    [Fact]
    public void Enrich_NonTextInlineBeforeNcn_LinksNcn()
    {
        mockCitations.Setup(c => c.Normalize("[2020] EWCA Civ 123")).Returns("[2020] EWCA Civ 123");
        IInline[] input =
        [
            Text("[2021] UKSC 50"),
            new WLineBreak(),
            new WText("On appeal from: [2020] EWCA Civ 123", BoldStyling)
        ];

        var result = caseLawRef.Enrich(input, OnAppealFromPattern).ToArray();

        result.Length.ShouldBe(4);
        result[0].ShouldBeSameAs(input[0]);
        result[1].ShouldBeSameAs(input[1]);
        result[2].ShouldBeOfType<WText>().Text.ShouldBe("On appeal from: ");
        var wRef = result[3].ShouldBeOfType<WRef>();
        wRef.Text.ShouldBe("[2020] EWCA Civ 123");
        wRef.Href.ShouldBe("https://caselaw.nationalarchives.gov.uk/ewca/civ/2020/123");
    }

    [Fact]
    public void Enrich_NcnThatDoesNotNormalize_ReturnsSameInlines()
    {
        mockCitations.Setup(c => c.Normalize("[2020] EWCA Civ 000")).Returns((string?)null);
        IInline[] input = [new WText("On appeal from: [2020] EWCA Civ 000", BoldStyling)];

        var result = caseLawRef.Enrich(input, OnAppealFromPattern);

        result.ShouldBeSameAs(input);
    }
}
