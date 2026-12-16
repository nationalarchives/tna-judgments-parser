using System;
using System.Xml;

using Backlog;
using Backlog.Csv;
using Backlog.Src;

using test;

using Xunit;

namespace NationalArchives.FindCaseLaw.Backlog.Tests.MetadataTests;

public class TestStub
{
    private readonly DateTime dummyDate = new(1000, 01, 01, 00, 00, 00, 00, DateTimeKind.Utc);

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("")]
    public void Stub_WithoutNCN_DoesNotHaveUkCite(string? blankNcn)
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Ncn = blankNcn
        };

        var resultXml = Act(line);

        resultXml.DoesNotHaveNodeWithName("uk:cite");
    }

    [Theory]
    [InlineData("[2023] UKUT 123 (IAC)")]
    [InlineData("[2023] EWCA Civ 123 & 124")]
    public void Stub_WithNCN_AppearsCorrectlyInXml(string ncn)
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Ncn = ncn
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:cite", ncn);
    }

    [Fact]
    public void Stub_WithSingleJurisdiction_AppearsInXmlAsUkJurisdiction()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Jurisdictions = ["new jurisdiction"]
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary").Which().HasChildMatching("uk:jurisdiction", "new jurisdiction");
    }

    [Fact]
    public void Stub_WithMultipleJurisdictions_AppearInXmlAsUkJurisdictions()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Jurisdictions = ["new jurisdiction", "other new jurisdiction"]
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary").Which()
                 .HasChildMatching("uk:jurisdiction", "new jurisdiction")
                 .And().HasChildMatching("uk:jurisdiction", "other new jurisdiction");
    }

    [Fact]
    public void Stub_WithNoJurisdiction_DoesNotAppearInXml()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            Jurisdictions = []
        };

        var resultXml = Act(line);

        resultXml.DoesNotHaveNodeWithName("uk:jurisdiction");
    }

    [Fact]
    public void Stub_WithWebArchivingLink_AppearsInXmlAsUkWebarchiving()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            WebArchiving = "a web archive link"
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary").Which()
                 .HasChildMatching("uk:webarchiving", "a web archive link");
    }

    [Fact]
    public void Stub_WithNoWebArchivingLink_DoesNotAppearInXml()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            WebArchiving = null
        };

        var resultXml = Act(line);

        resultXml.DoesNotHaveNodeWithName("uk:webarchiving");
    }

    [Fact]
    public void Stub_WithDummyDate_ReferencesDummyEvent()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { DecisionDateTime = dummyDate };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("references")
                 .Which().HasChildMatching("TLCEvent", "",
                     ("eId", "dummy"),
                     ("href", "#"),
                     ("showAs", "dummy"));
    }

    [Fact]
    public void Stub_WithDummyDate_DoesNotHaveLifecycle()
    {
        // Arrange
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            DecisionDateTime = DateTime.Parse("1000-01-01")
        };
        var metadata = MetadataTransformer.MakeMetadata(line);

        // Act
        var stub = Stub.Make(metadata);
        var xml = stub.Serialize();

        // Assert
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        doc.DoesNotHaveNodeWithName("lifecycle");
    }

    [Fact]
    public void Stub_WithNormalDate_AppearsInXmlAsDecisionDate()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            DecisionDateTime = new DateTime(2025, 01, 01, 0, 0, 0, DateTimeKind.Utc)
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("lifecycle")
                 .Which().HasChildMatching("eventRef", "",
                     ("date", "2025-01-01"),
                     ("refersTo", "#decision"),
                     ("source", "#"));
        resultXml.HasSingleNodeWithName("references")
                 .Which().HasChildMatching("TLCEvent", "",
                     ("eId", "decision"),
                     ("href", "#"),
                     ("showAs", "decision"));
    }

    [Fact]
    public void Stub_WithNcn_GetsYearFromNcn()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { Ncn = "[2024] UKFTT 2345 (GRC)" };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:year", "2024");
    }

    [Fact]
    public void Stub_WithNcn_GetsNumberFromNcn()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { Ncn = "[2024] UKFTT 2345 (GRC)" };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:number", "2345");
    }

    [Fact]
    public void Stub_WithoutNcn_UsesDateAsYear()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with
        {
            DecisionDateTime = new DateTime(2019, 03, 21, 0, 0, 0, DateTimeKind.Utc)
        };

        var resultXml = Act(line);

        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:year", "2019");
    }

    [Fact]
    public void Stub_WithDummyDateAndWithoutNcn_HasNoUkYear()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants with { DecisionDateTime = dummyDate };

        var resultXml = Act(line);

        resultXml.DoesNotHaveNodeWithName("uk:year");
    }

    [Fact]
    public void Stub_WithoutNcn_HasNoUkNumber()
    {
        var line = CsvMetadataLineHelper.DummyLineWithClaimants;

        var resultXml = Act(line);

        resultXml.DoesNotHaveNodeWithName("uk:number");
    }

    private static XmlDocument Act(CsvLine line)
    {
        var metadata = MetadataTransformer.MakeMetadata(line);

        var stub = Stub.Make(metadata);
        var xml = stub.Serialize();

        var doc = new XmlDocument();
        doc.LoadXml(xml);
        return doc;
    }
}
