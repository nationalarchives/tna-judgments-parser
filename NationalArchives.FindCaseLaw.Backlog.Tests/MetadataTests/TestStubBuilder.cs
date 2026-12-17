using System.Xml;

using Backlog;
using Backlog.Src;

using test;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

using Xunit;

namespace NationalArchives.FindCaseLaw.Backlog.Tests.MetadataTests;

public class TestStubBuilder
{
    private readonly StubBuilder stubBuilder = new();

    private static readonly StubMetadata BasicMetadata = new()
    {
        Court = Courts.GetByCode("UKFTT-GRC"),
        Date = new WNamedDate { Date = "2025-01-01", Name = "decision" },
        Name = "The claimants v The respondent",
        SourceFormat = "application/pdf"
    };

    private static readonly WNamedDate DummyDate =
        new() { Date = UK.Gov.Legislation.Judgments.AkomaNtoso.Metadata.DummyDate, Name = "dummy" };

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("")]
    public void Build_WithoutCite_DoesNotHaveUkCite(string? blankCite)
    {
        var metadata = BasicMetadata with { Cite = blankCite };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("uk:cite");
    }

    [Theory]
    [InlineData("[2023] UKUT 123 (IAC)")]
    [InlineData("[2023] EWCA Civ 123 & 124")]
    public void Build_WithCite_AppearsCorrectlyInXml(string cite)
    {
        var metadata = BasicMetadata with { Cite = cite };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:cite", cite);
    }

    [Fact]
    public void Build_WithSingleJurisdiction_AppearsInXmlAsUkJurisdiction()
    {
        var metadata = BasicMetadata with { Jurisdictions = [new OutsideJurisdiction { ShortName = "new jurisdiction" }] };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary").Which().HasChildMatching("uk:jurisdiction", "new jurisdiction");
    }

    [Fact]
    public void Build_WithMultipleJurisdictions_AppearInXmlAsUkJurisdictions()
    {
        var metadata = BasicMetadata with
        {
            Jurisdictions =
            [
                new OutsideJurisdiction { ShortName = "new jurisdiction" },
                new OutsideJurisdiction { ShortName = "other new jurisdiction" }
            ]
        };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary").Which()
                 .HasChildMatching("uk:jurisdiction", "new jurisdiction")
                 .And().HasChildMatching("uk:jurisdiction", "other new jurisdiction");
    }

    [Fact]
    public void Build_WithNoJurisdiction_DoesNotAppearInXml()
    {
        var metadata = BasicMetadata with { Jurisdictions = [] };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("uk:jurisdiction");
    }

    [Fact]
    public void Build_WithWebArchivingLink_AppearsInXmlAsUkWebarchiving()
    {
        var metadata = BasicMetadata with { WebArchivingLink = "a web archive link" };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary").Which()
                 .HasChildMatching("uk:webarchiving", "a web archive link");
    }

    [Fact]
    public void Build_WithNoWebArchivingLink_DoesNotAppearInXml()
    {
        var metadata = BasicMetadata with { WebArchivingLink = null };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("uk:webarchiving");
    }

    [Fact]
    public void Build_WithDummyDate_DoesNotHaveTlcEvent()
    {
        var metadata = BasicMetadata with { Date = DummyDate };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("references")
                 .Which().DoesNotHaveChildWithName("TLCEvent");
    }

    [Fact]
    public void Build_WithDummyDate_DoesNotHaveLifecycle()
    {
        var metadata = BasicMetadata with { Date = DummyDate };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("lifecycle");
    }

    [Fact]
    public void Build_WithDecisionDate_AppearsInXmlAsDecisionDate()
    {
        var metadata = BasicMetadata with { Date = new WNamedDate { Date = "2025-01-01", Name = "decision" } };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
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
    public void Build_WithYear_AppearsInXmlAsUkYear()
    {
        var metadata = BasicMetadata with { Year = 2024 };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:year", "2024");
    }

    [Fact]
    public void Build_WithoutYear_HasNoUkYear()
    {
        var metadata = BasicMetadata with { Year = null };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("uk:year");
    }

    [Fact]
    public void Build_WithNumber_AppearsInXmlAsUkNumber()
    {
        var metadata = BasicMetadata with { Number = 2345 };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.HasSingleNodeWithName("proprietary")
                 .Which().HasChildMatching("uk:number", "2345");
    }

    [Fact]
    public void Build_WithoutNumber_HasNoUkNumber()
    {
        var metadata = BasicMetadata with { Number = null };

        var result = stubBuilder.Build(metadata);

        var resultXml = ToXml(result);
        resultXml.DoesNotHaveNodeWithName("uk:number");
    }

    private static XmlDocument ToXml(string xml)
    {
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        return doc;
    }
}
