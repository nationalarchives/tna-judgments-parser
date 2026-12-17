using System;

using Microsoft.Extensions.Logging;

using Moq;

using NationalArchives.FindCaseLaw.Utils.Metadata;
using NationalArchives.FindCaseLaw.Utils.Metadata.Enums;

using test.Mocks;

using TRE.FindCaseLaw.Inputs;

using UK.Gov.Legislation.Judgments;
using UK.Gov.NationalArchives.Judgments.Api;

using Xunit;

namespace test.TRE.FindCaseLaw.Inputs;

public class TestInputHelper
{
    private readonly ILogger<InputHelper> logger = new MockLogger<InputHelper>().Object;
    private readonly Mock<ICitations> mockCitations = new();
    private readonly InputHelper inputHelper;

    public TestInputHelper()
    {
        inputHelper = new InputHelper(logger, mockCitations.Object);
    }

    [Fact]
    public void TesMBadDocType()
    {
        ParserInputs inputs = new() { DocumentType = "unrecognized" };
        Assert.Throws<ArgumentException>(() => { inputHelper.GetHint(inputs); });
    }

    [Fact]
    public void TestMissingDocType()
    {
        ParserInputs inputs = new() { Metadata = new InputMetadata { URI = "uksc/1900/1" } };
        Assert.Throws<ArgumentException>(() => { inputHelper.GetMetadata(inputs); });
    }

    [Fact]
    public void TestBadUri()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { URI = "not/supported" }
        };
        Assert.Throws<ArgumentException>(() => { inputHelper.GetMetadata(inputs); });
    }

    [Fact]
    public void TestNewStyleUri()
    {
        /// FCL may pass UUID-based URIs 
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { URI = "d-00000000-0000-0000-ffff-000000000000" }
        };
        inputHelper.GetMetadata(inputs);
    }

    [Fact]
    public void TestBadCite()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { Cite = "[1900] BAD 1" }
        };
        Assert.Throws<FormatException>(() => { inputHelper.GetMetadata(inputs); });
    }

    [Fact]
    public void TestBadCourt()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { Court = "UKCS" }
        };
        Assert.Throws<ArgumentException>(() => { inputHelper.GetMetadata(inputs); });
    }

    [Fact]
    public void TestHintFromCourt()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { Court = "UKSC" }
        };
        var hint = inputHelper.GetHint(inputs);
        Assert.Equal(Hint.UKSC, hint);
    }

    [Fact]
    public void TestBadDate()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata { Date = "1900-0" }
        };
        Assert.Throws<FormatException>(() => { inputHelper.GetMetadata(inputs); });
    }

    [Fact]
    public void TestConflictingURIandCite()
    {
        ParserInputs inputs = new()
        {
            DocumentType = ParserInputs.JudgmentDocumentType,
            Metadata = new InputMetadata
            {
                URI = "uksc/1900/1",
                Cite = "[1900] UKPC 2"
            }
        };
        mockCitations.Setup(c => c.IsValidUriComponent("uksc/1900/1")).Returns(true);
        mockCitations.Setup(c => c.Normalize("[1900] UKPC 2")).Returns("[1900] UKPC 2");
        mockCitations.Setup(c => c.MakeUriComponent("[1900] UKPC 2")).Returns("ukpc/1900/2");
        var exception = Record.Exception(() => { inputHelper.GetMetadata(inputs); });
        Assert.Null(exception);
    }

    [Fact]
    public void GetRoute_MetadataFieldsPresent_ReturnsEui()
    {
        ParserInputs inputs = new()
        {
            Metadata = new InputMetadata
            {
                StructuredMetadataFields =
                [
                    new MetadataField<string>
                    {
                        Name = MetadataFieldName.Name,
                        Source = MetadataSource.External,
                        Value = "A v B"
                    }
                ]
            }
        };
        Assert.Equal(Route.Eui, inputHelper.GetRoute(inputs));
    }

    [Theory]
    [InlineData("EWCA", Route.Eui)]
    [InlineData(null, Route.Tdr)]
    [InlineData("", Route.Tdr)]
    [InlineData("  ", Route.Tdr)]
    public void GetRoute_EmptyMetadataFields_ReturnsEuiOnlyWhenThereIsACourt(string court, Route expectedRoute)
    {
        ParserInputs inputs = new() { Metadata = new InputMetadata { Court = court, StructuredMetadataFields = [] } };
        Assert.Equal(expectedRoute, inputHelper.GetRoute(inputs));
    }

    [Fact]
    public void GetRoute_NoMetadata_ReturnsTdr()
    {
        Assert.Equal(Route.Tdr, inputHelper.GetRoute(new ParserInputs()));
    }

    [Fact]
    public void GetRoute_MetadataWithoutFieldsOrCourt_ReturnsTdr()
    {
        ParserInputs inputs = new() { Metadata = new InputMetadata { Name = "A v B" } };
        Assert.Equal(Route.Tdr, inputHelper.GetRoute(inputs));
    }

    [Theory]
    [InlineData("https://example.com/files/My%20Judgment.docx", null, "My Judgment.docx")]
    [InlineData("https://example.com/files/judgment.docx?token=abc", null, "judgment.docx")]
    [InlineData(null, "uploads/abc/input.docx", "input.docx")]
    [InlineData("", "input.docx", "input.docx")]
    [InlineData("https://example.com/files/from-url.docx", "from-key.docx", "from-url.docx")]
    [InlineData(null, null, "")]
    public void GetSourceFilename_DocumentUrlAndOrInputKey_ReturnsFilenameFromUrlElseKey(string documentUrl, string s3InputKey,
        string expectedFilename)
    {
        ParserInputs inputs = new() { DocumentUrl = documentUrl, S3InputKey = s3InputKey };
        Assert.Equal(expectedFilename, inputHelper.GetSourceFilename(inputs));
    }
}
