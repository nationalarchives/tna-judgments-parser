using System;

using Backlog.Src;
using Backlog.Tracking;

using Microsoft.Extensions.Time.Testing;

using Moq;

using Shouldly;

using UK.Gov.Legislation.Judgments;

using Xunit;

namespace NationalArchives.FindCaseLaw.Backlog.Tests.MetadataTests;

public class TestMakeMetadata
{
    private readonly DateTime dummyDate = new(1000, 01, 01, 00, 00, 00, 00, DateTimeKind.Utc);

    private readonly Mock<ICitations> mockCitations = new();
    private readonly MetadataTransformer metadataTransformer;

    public TestMakeMetadata()
    {
        metadataTransformer = new MetadataTransformer(BacklogParserOptionsHelper.Create(), new FakeTimeProvider(),
            Mock.Of<ITracker>(), mockCitations.Object);
    }

    [Fact]
    public void MakeMetadata_WithBasicLine_CreatesCorrectMetadata()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLine with
        {
            id = "123",
            Court = "UKFTT-GRC",
            DecisionDateTime = new DateTime(2023, 01, 14, 14, 30, 00, DateTimeKind.Utc),
            CaseNo = ["ABC/2023/001"],
            Claimants = "John Smith",
            Respondent = "HMRC",
            HeadnoteSummary = "This is a test headnote summary",
            MainCategory = "Immigration",
            MainSubcategory = "Asylum",
            SecCategory = "Human Rights",
            SecSubcategory = "Article 8",
            FilePath = "/path/to/test-document.pdf",
            Extension = ".pdf"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(JudgmentType.Decision, result.Type);
        Assert.Equal(Courts.FirstTierTribunal_GRC, result.Court);
        Assert.Equal("2023-01-14", result.Date.Date);
        Assert.Equal("decision", result.Date.Name);
        Assert.Equal("John Smith v HMRC", result.Name);
        Assert.NotNull(result.CaseNumbers);
        var caseNumber = Assert.Single(result.CaseNumbers);
        Assert.Equal("ABC/2023/001", caseNumber);
        Assert.Equal("application/pdf", result.SourceFormat);
        Assert.Equal(2, result.Parties.Count);

        var firstParty = result.Parties.Find(p => p.Role == PartyRole.Claimant);
        var secondParty = result.Parties.Find(p => p.Role == PartyRole.Respondent);

        Assert.NotNull(firstParty);
        Assert.Equal("John Smith", firstParty.Name);
        Assert.NotNull(secondParty);
        Assert.Equal("HMRC", secondParty.Name);
    }

    [Fact]
    public void MakeMetadata_WithAppellants_CreatesCorrectMetadata()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLine with
        {
            id = "124",
            FilePath = "/test/data/test.pdf",
            Court = "UKFTT-GRC",
            DecisionDateTime = new DateTime(2023, 01, 14, 14, 30, 00, DateTimeKind.Utc),
            CaseNo = ["ABC/2023/002"],
            Appellants = "Jane Doe",
            Respondent = "Home Office",
            MainCategory = "Immigration",
            MainSubcategory = "Asylum",
            Extension = ".pdf"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(JudgmentType.Decision, result.Type);
        Assert.Equal(Courts.FirstTierTribunal_GRC, result.Court);
        Assert.Equal("2023-01-14", result.Date.Date);
        Assert.Equal("decision", result.Date.Name);
        Assert.Equal("Jane Doe v Home Office", result.Name);
        Assert.NotNull(result.CaseNumbers);
        var caseNumber = Assert.Single(result.CaseNumbers);
        Assert.Equal("ABC/2023/002", caseNumber);
        Assert.Equal("application/pdf", result.SourceFormat);
        Assert.Equal(2, result.Parties.Count);

        var firstParty = result.Parties.Find(p => p.Role == PartyRole.Appellant);
        var secondParty = result.Parties.Find(p => p.Role == PartyRole.Respondent);

        Assert.NotNull(firstParty);
        Assert.Equal("Jane Doe", firstParty.Name);
        Assert.NotNull(secondParty);
        Assert.Equal("Home Office", secondParty.Name);
    }

    [Fact]
    public void MakeMetadata_WithDocxFile_SetsCorrectSourceFormat()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Extension = ".docx"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", result.SourceFormat);
    }

    [Fact]
    public void MakeMetadata_WithDocFile_SetsCorrectSourceFormat()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Extension = ".doc"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", result.SourceFormat);
    }

    [Fact]
    public void MakeMetadata_WithUnsupportedExtension_ThrowsException()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Extension = ".txt"
        };

        // Act & Assert
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => metadataTransformer.MakeMetadata(line));
        Assert.Contains("Unexpected extension .txt", ex.Message);
    }

    [Fact]
    public void MakeMetadata_WithNewDate_UsesFirstTierTribunal()
    {
        // Arrange - Date on or after 2010-01-18
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Court = "UKFTT-GRC",
            DecisionDateTime = new DateTime(2010, 01, 10, 14, 30, 00, DateTimeKind.Utc)
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal(Courts.FirstTierTribunal_GRC, result.Court);
    }

    [Fact]
    public void MakeMetadata_WithComplexFileNumbers_CreatesCorrectCaseNumber()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            CaseNo = ["IA/12345/2023"],
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal("IA/12345/2023", result.CaseNumbers[0]);
    }

    [Fact]
    public void MakeMetadata_DecisionDate_ParsesCorrectly()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            DecisionDateTime = new DateTime(2023, 12, 25, 15, 45, 30, DateTimeKind.Utc),
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal("2023-12-25", result.Date.Date);
        Assert.Equal("decision", result.Date.Name);
    }

    [Fact]
    public void MakeMetadata_WithNCN_SetsCitePropertyWithCleanedNcn()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Ncn = "[2023] UKUT 00123 (IAC)"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("[2023] UKUT 123 (IAC)", result.Cite);
    }

    [Fact]
    public void MakeMetadata_WithoutNCN_CitePropertyIsNull()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            // ncn is not set
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.Cite);
    }

    [Fact]
    public void MakeMetadata_WithWebArchiving_SetsWebArchivingLinkProperty()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            WebArchiving = "http://webarchivelink"
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Equal("http://webarchivelink", result.WebArchivingLink);
    }

    [Fact]
    public void MakeMetadata_WithJurisdiction_SetsJurisdictionProperty()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Jurisdictions = ["Transport"]
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        var actualJurisdiction = Assert.Single(result.Jurisdictions);
        Assert.Equal("Transport", actualJurisdiction.ShortName);
    }

    [Fact]
    public void MakeMetadata_WithoutJurisdiction_JurisdictionPropertyIsEmpty()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Jurisdictions = []
        };

        // Act
        var result = metadataTransformer.MakeMetadata(line);

        // Assert
        Assert.Empty(result.Jurisdictions);
    }

    [Fact]
    public void MakeMetadata_WithDummyDate_SetsNamedDateToDummy()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { DecisionDateTime = dummyDate };

        var result = metadataTransformer.MakeMetadata(line);

        result.Date.Date.ShouldBe("1000-01-01");
        result.Date.Name.ShouldBe("dummy");
    }

    [Fact]
    public void MakeMetadata_WithRealDate_SetsNamedDateToDecision()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            DecisionDateTime = new DateTime(2020, 11, 05, 01, 00, 00, DateTimeKind.Utc)
        };

        var result = metadataTransformer.MakeMetadata(line);

        result.Date.Date.ShouldBe("2020-11-05");
        result.Date.Name.ShouldBe("decision");
    }

    [Fact]
    public void MakeMetadata_WithNcn_SetsYearFromNcn()
    {
        const string ncn = "[2024] UKFTT 2345 (GRC)";
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { Ncn = ncn };
        mockCitations.Setup(c => c.YearFromNcn(ncn)).Returns(2024);

        var result = metadataTransformer.MakeMetadata(line);

        result.Year.ShouldBe(2024);
    }

    [Fact]
    public void MakeMetadata_WithNcn_SetsNumberFromNcn()
    {
        const string ncn = "[2024] UKFTT 2345 (GRC)";
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { Ncn = ncn };
        mockCitations.Setup(c => c.NumberFromNcn(ncn)).Returns(2345);

        var result = metadataTransformer.MakeMetadata(line);

        result.Number.ShouldBe(2345);
    }

    [Fact]
    public void MakeMetadata_WithoutNcn_UsesDateAsYear()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Ncn = null,
            DecisionDateTime = new DateTime(2019, 03, 21, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = metadataTransformer.MakeMetadata(line);

        result.Year.ShouldBe(2019);
    }

    [Fact]
    public void MakeMetadata_WithDummyDateAndWithoutNcn_SetsYearToNull()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { DecisionDateTime = dummyDate };

        var result = metadataTransformer.MakeMetadata(line);

        result.Year.ShouldBe(null);
    }

    [Fact]
    public void MakeMetadata_WithoutNcn_SetsNumberToNull()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants;

        var result = metadataTransformer.MakeMetadata(line);

        result.Number.ShouldBe(null);
    }
}
