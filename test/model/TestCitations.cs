#nullable enable

using System;

using Shouldly;

using UK.Gov.Legislation.Judgments;

using Xunit;

namespace test.model;

public class TestCitations
{
    private readonly Citations citations = new();

    [Theory]
    [InlineData("[2020] UKSC 1", "[2020] UKSC 1")]
    [InlineData("[2020] uksc 01", "[2020] UKSC 1")]
    [InlineData("[2020] UKPC 5", "[2020] UKPC 5")]
    [InlineData("  [2020]   UKSC   1  ", "[2020] UKSC 1")]
    public void Normalize_UkscAndUkpc_ReturnsCanonicalForm(string cite, string expected)
    {
        citations.Normalize(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] EWCA CIV 5", "[2020] EWCA Civ 5")]
    [InlineData("[2020] EWCA crim 007", "[2020] EWCA Crim 7")]
    [InlineData("[2020[ EWCA Civ 7", "[2020] EWCA Civ 7")]
    [InlineData("[2020] EWCA 5 (Civ)", "[2020] EWCA Civ 5")]
    [InlineData("[2020] EWCA 5 Crim", "[2020] EWCA Crim 5")]
    public void Normalize_Ewca_ReturnsCanonicalForm(string cite, string expected)
    {
        citations.Normalize(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] EWHC 5 (ADMIN)", "[2020] EWHC 5 (Admin)")]
    [InlineData("2020 EWCH 05 Ch", "[2020] EWHC 5 (Ch)")]
    [InlineData("[2020] EHWC 5 (Comm)", "[2020] EWHC 5 (Comm)")]
    [InlineData("[2020] EWHC 5 (KB)", "[2020] EWHC 5 (KB)")]
    [InlineData("[2020] EWHC 05 (TCC)", "[2020] EWHC 5 (TCC)")]
    [InlineData("[2026] EWHC 5 (bP)", "[2026] EWHC 5 (BP)")]
    [InlineData("[2026] EHWC 5 (BP)", "[2026] EWHC 5 (BP)")]
    [InlineData("[2020] EWHC 5 (ADMLTY)", "[2020] EWHC 5 (Admlty)")]
    [InlineData("[2020] EWHC 5 (costs)", "[2020] EWHC 5 (Costs)")]
    [InlineData("[2020] EWHC 5 (FAM)", "[2020] EWHC 5 (Fam)")]
    [InlineData("[2020] EWHC 5 (pat)", "[2020] EWHC 5 (Pat)")]
    [InlineData("[2020] EWHC 5 (ipec)", "[2020] EWHC 5 (IPEC)")]
    [InlineData("[2020] EWHC 5 (qb)", "[2020] EWHC 5 (QB)")]
    [InlineData("[2020] EWHC 5 (scco)", "[2020] EWHC 5 (SCCO)")]
    public void Normalize_Ewhc_ReturnsCanonicalForm(string cite, string expected)
    {
        citations.Normalize(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] EWFC 5", "[2020] EWFC 5")]
    [InlineData("[2020] ewcop 007", "[2020] EWCOP 7")]
    [InlineData("[2020] EWFC 5 (B)", "[2020] EWFC 5 (B)")]
    [InlineData("[2020] EWCOP 5 (T1)", "[2020] EWCOP 5 (T1)")]
    [InlineData("[2020] EWCC 5", "[2020] EWCC 5")]
    [InlineData("[2020] EWCR 5", "[2020] EWCR 5")]
    [InlineData("[2020] ewfc 5 (b)", "[2020] EWFC 5 (B)")]
    [InlineData("[2020] EWCOP 5 (t2)", "[2020] EWCOP 5 (T2)")]
    [InlineData("[2020] EWCOP 5 (T3)", "[2020] EWCOP 5 (T3)")]
    [InlineData("[2020] ewcc 05", "[2020] EWCC 5")]
    [InlineData("[2020] ewcr 05", "[2020] EWCR 5")]
    public void Normalize_FamilyAndCourtOfProtectionCourts_ReturnsCanonicalForm(string cite, string expected)
    {
        citations.Normalize(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] UKUT 5 (IAC)", "[2020] UKUT 5 (IAC)")]
    [InlineData("2020] UKUT 05(LC)", "[2020] UKUT 5 (LC)")]
    [InlineData("[2020] UKAIT 5", "[2020] UKAIT 5")]
    [InlineData("2020 UKAIT 5", "[2020] UKAIT 5")]
    [InlineData("[2020] EAT 5", "[2020] EAT 5")]
    [InlineData("2020 EAT 5", "[2020] EAT 5")]
    [InlineData("[2020] UKFTT 5 (TC)", "[2020] UKFTT 5 (TC)")]
    [InlineData("[2020] UKIPTrib 5", "[2020] UKIPTrib 5")]
    [InlineData("[2020] ukiptrib 05", "[2020] UKIPTrib 5")]
    [InlineData("[2020] UKUT 5 (aac)", "[2020] UKUT 5 (AAC)")]
    [InlineData("[2020] UKUT 5 (TCC)", "[2020] UKUT 5 (TCC)")]
    [InlineData("[2020[ UKUT 5 (IAC)", "[2020] UKUT 5 (IAC)")]
    [InlineData("[2020] UKFTT 5 (grc)", "[2020] UKFTT 5 (GRC)")]
    [InlineData("[2020] UKFTT 5 (PC)", "[2020] UKFTT 5 (PC)")]
    [InlineData("[2020] UKFTT 5 (HESC)", "[2020] UKFTT 5 (HESC)")]
    public void Normalize_TribunalCourts_ReturnsCanonicalForm(string cite, string expected)
    {
        citations.Normalize(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("not a citation")]
    [InlineData("[2020] MADEUP 5")]
    [InlineData("")]
    [InlineData("2020 EWHC 5 KB")] // unlike Admin, Ch etc., the upper-case EWHC codes need a bracketed year
    [InlineData("2020 UKUT 5 (IAC)")] // UKUT needs a closing bracket after the year
    [InlineData("2020 UKFTT 5 (TC)")]
    [InlineData("2020 EWFC 5")]
    [InlineData("2020 UKSC 1")]
    public void Normalize_UnrecognisedFormat_ReturnsNull(string cite)
    {
        citations.Normalize(cite).ShouldBeNull();
    }

    [Fact]
    public void Normalize_NullCite_Throws()
    {
        Should.Throw<ArgumentNullException>(() => citations.Normalize(null!));
    }

    [Theory]
    [InlineData("[2020] UKSC 0")]
    [InlineData("[2020] EWCA Civ 00")]
    [InlineData("[2020] EWCA 0 (Crim)")]
    [InlineData("[2020] EWHC 0 (Ch)")]
    [InlineData("[2020] EWHC 0 (KB)")]
    [InlineData("[2020] EWFC 0")]
    [InlineData("[2020] EWFC 0 (B)")]
    [InlineData("[2020] EWCOP 0 (T1)")]
    [InlineData("[2020] EWCC 0")]
    [InlineData("[2020] EWCR 0")]
    [InlineData("[2020] UKUT 0 (IAC)")]
    [InlineData("[2020] UKAIT 0")]
    [InlineData("[2020] EAT 0")]
    [InlineData("[2020] UKFTT 0 (TC)")]
    [InlineData("[2020] UKIPTrib 0")]
    public void Normalize_NumberIsAllZeros_ReturnsNull(string cite)
    {
        // the leading-zero strip leaves an empty string, so the match is treated as non-authoritative
        citations.Normalize(cite).ShouldBeNull();
    }

    [Theory]
    [InlineData("[2020] UKSC 1", "uksc/2020/1")]
    [InlineData("[2020] UKPC 5", "ukpc/2020/5")]
    [InlineData("[2020] EWCA Civ 1", "ewca/civ/2020/1")]
    [InlineData("[2020] EWCA Crim 1", "ewca/crim/2020/1")]
    [InlineData("[2020] EWHC 5 (Admin)", "ewhc/admin/2020/5")]
    [InlineData("[2020] EWFC 5", "ewfc/2020/5")]
    [InlineData("[2020] EWCOP 5", "ewcop/2020/5")]
    [InlineData("[2020] EWFC 5 (B)", "ewfc/b/2020/5")]
    [InlineData("[2020] EWCOP 5 (T1)", "ewcop/t1/2020/5")]
    [InlineData("[2020] EWCC 5", "ewcc/2020/5")]
    [InlineData("[2020] EWCR 5", "ewcr/2020/5")]
    [InlineData("[2020] UKUT 5 (IAC)", "ukut/iac/2020/5")]
    [InlineData("[2020] UKAIT 5", "ukait/2020/5")]
    [InlineData("[2020] EAT 5", "eat/2020/5")]
    [InlineData("[2020] UKFTT 5 (TC)", "ukftt/tc/2020/5")]
    [InlineData("[2020] UKIPTrib 5", "ukiptrib/2020/5")]
    [InlineData("[2026] EWHC 5 (BP)", "ewhc/bp/2026/5")]
    [InlineData("[2020] EWHC 5 (Admlty)", "ewhc/admlty/2020/5")]
    [InlineData("[2020] EWHC 5 (SCCO)", "ewhc/scco/2020/5")]
    [InlineData("[2020] EWCOP 5 (T3)", "ewcop/t3/2020/5")]
    [InlineData("[2020] UKUT 5 (AAC)", "ukut/aac/2020/5")]
    [InlineData("[2020] UKFTT 5 (HESC)", "ukftt/hesc/2020/5")]
    public void MakeUriComponent_NormalizedCitation_ReturnsLowercaseUriPath(string normalized, string expected)
    {
        citations.MakeUriComponent(normalized).ShouldBe(expected);
    }

    [Theory]
    [InlineData("[2020] UKSC 01", "uksc/2020/1")]
    [InlineData("[2020] EWCA Civ 007", "ewca/civ/2020/7")]
    [InlineData("[2020] EWHC 0042 (Ch)", "ewhc/ch/2020/42")]
    public void MakeUriComponent_NumberWithLeadingZeros_DropsLeadingZeros(string cite, string expected)
    {
        citations.MakeUriComponent(cite).ShouldBe(expected);
    }

    [Theory]
    [InlineData("not a citation")]
    [InlineData("[2020] uksc 1")] // MakeUriComponent expects an already-normalized (uppercase) citation
    [InlineData("")]
    public void MakeUriComponent_UnrecognisedOrDenormalizedInput_ReturnsNull(string normalized)
    {
        citations.MakeUriComponent(normalized).ShouldBeNull();
    }

    [Fact]
    public void MakeUriComponent_NullInput_Throws()
    {
        Should.Throw<ArgumentNullException>(() => citations.MakeUriComponent(null!));
    }

    [Theory]
    [InlineData("uksc/2020/1")]
    [InlineData("ewca/civ/2020/1")]
    [InlineData("ewcop/t1/2020/5")]
    [InlineData("ewca/civ/2020/1/press-summary/2")]
    public void IsValidUriComponent_WellFormedUri_ReturnsTrue(string uri)
    {
        citations.IsValidUriComponent(uri).ShouldBeTrue();
    }

    [Theory]
    [InlineData("EWCA/civ/2020/1")] // uppercase is not accepted
    [InlineData("ewca/civ/2020")] // missing case number
    [InlineData("ewca//2020/1")] // empty subdivision segment
    [InlineData("2020/1")] // missing court
    [InlineData("")]
    public void IsValidUriComponent_MalformedUri_ReturnsFalse(string uri)
    {
        citations.IsValidUriComponent(uri).ShouldBeFalse();
    }

    [Fact]
    public void IsValidUriComponent_NullUri_Throws()
    {
        Should.Throw<ArgumentNullException>(() => citations.IsValidUriComponent(null!));
    }

    [Theory]
    [InlineData("uksc/2020/1", 2020)]
    [InlineData("ewca/civ/2020/1", 2020)]
    [InlineData("ewftt/tc/1999/42", 1999)]
    public void YearFromUriComponent_ValidUri_ReturnsYear(string uri, int expected)
    {
        citations.YearFromUriComponent(uri).ShouldBe(expected);
    }

    [Fact]
    public void YearFromUriComponent_NullUri_ReturnsNull()
    {
        citations.YearFromUriComponent(null).ShouldBeNull();
    }

    [Fact]
    public void YearFromUriComponent_UnrecognisedUri_Throws()
    {
        // the method assumes a matching uri and parses an empty capture group when it doesn't find one
        Should.Throw<FormatException>(() => citations.YearFromUriComponent("not a uri"));
    }

    [Theory]
    [InlineData("uksc/2020/1", 1)]
    [InlineData("ewca/civ/2020/42", 42)]
    [InlineData("ewftt/tc/1999/007", 7)]
    public void NumberFromUriComponent_ValidUri_ReturnsNumber(string uri, int expected)
    {
        citations.NumberFromUriComponent(uri).ShouldBe(expected);
    }

    [Fact]
    public void NumberFromUriComponent_NullUri_ReturnsNull()
    {
        citations.NumberFromUriComponent(null).ShouldBeNull();
    }

    [Fact]
    public void NumberFromUriComponent_UnrecognisedUri_Throws()
    {
        Should.Throw<FormatException>(() => citations.NumberFromUriComponent("not a uri"));
    }

    [Theory]
    [InlineData("[2020] UKSC 1", 2020)]
    [InlineData("[2019] EWCA Civ 42", 2019)]
    [InlineData("[2018] EWHC 5 (Ch)", 2018)]
    [InlineData("[2017] EWFC 7 (B)", 2017)]
    [InlineData("[2016] UKUT 123 (IAC)", 2016)]
    public void YearFromNcn_NormalizedNcn_ReturnsYear(string ncn, int expected)
    {
        citations.YearFromNcn(ncn).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a citation")]
    [InlineData("[2020] uksc 1")]
    public void YearFromNcn_NullUnrecognisedOrDenormalizedNcn_ReturnsNull(string? ncn)
    {
        citations.YearFromNcn(ncn).ShouldBeNull();
    }

    [Theory]
    [InlineData("[2020] UKSC 1", 1)]
    [InlineData("[2019] EWCA Civ 42", 42)]
    [InlineData("[2018] EWHC 5 (Ch)", 5)]
    [InlineData("[2017] EWFC 7 (B)", 7)]
    [InlineData("[2016] UKUT 123 (IAC)", 123)]
    public void NumberFromNcn_NormalizedNcn_ReturnsNumber(string ncn, int expected)
    {
        citations.NumberFromNcn(ncn).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a citation")]
    [InlineData("[2020] uksc 1")]
    public void NumberFromNcn_NullUnrecognisedOrDenormalizedNcn_ReturnsNull(string? ncn)
    {
        citations.NumberFromNcn(ncn).ShouldBeNull();
    }
}
