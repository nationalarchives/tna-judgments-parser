using Backlog;
using Backlog.Csv;
using Backlog.Src;
using Backlog.Tracking;

using Microsoft.Extensions.Logging;

using Moq;

using Shouldly;

using UK.Gov.Legislation.Judgments;

using Xunit;

using Api = UK.Gov.NationalArchives.Judgments.Api;

namespace NationalArchives.FindCaseLaw.Backlog.Tests;

public class TestBacklogParserWorker
{
    private readonly CsvLine csvLine = CsvMetadataLineHelper.DummyLineWithClaimants;
    private readonly Mock<IMetadataTransformer> mockMetadataTransformer = new();
    private readonly Mock<IStubBuilder> mockStubBuilder = new();
    private readonly BacklogParserWorker backlogParserWorker;

    public TestBacklogParserWorker()
    {
        backlogParserWorker = new BacklogParserWorker(
            Mock.Of<ILogger<BacklogParserWorker>>(),
            Mock.Of<Api.IParser>(),
            Mock.Of<IBacklogFiles>(),
            Mock.Of<ICsvMetadataReader>(),
            Mock.Of<ITracker>(),
            Mock.Of<IBucket>(),
            mockMetadataTransformer.Object,
            mockStubBuilder.Object,
            BacklogParserOptionsHelper.Create());
    }

    [Fact]
    public void MakeStubResponse_SetsXmlFromStubBuilder()
    {
        var stubMetadata = new StubMetadata
        {
            Court = Courts.GetByCode("ET"),
            Date = Mock.Of<INamedDate>(d => d.Date == "2026-07-08"),
            Name = "some claimant v some respondent",
            Cite = "My NCN",
            SourceFormat = null!
        };
        mockMetadataTransformer.Setup(t => t.MakeMetadata(csvLine)).Returns(stubMetadata);
        mockStubBuilder.Setup(b => b.Build(stubMetadata)).Returns("<stub xml/>");

        var result = backlogParserWorker.MakeStubResponse(csvLine);

        result.Xml.ShouldBe("<stub xml/>");
    }

    [Fact]
    public void MakeStubResponse_CopiesStubMetadataIntoMeta()
    {
        var stubMetadata = new StubMetadata
        {
            Court = Courts.GetByCode("ET"),
            Date = Mock.Of<INamedDate>(d => d.Date == "2026-07-08"),
            Name = "some claimant v some respondent",
            Cite = "My NCN",
            SourceFormat = null!
        };
        mockMetadataTransformer.Setup(t => t.MakeMetadata(csvLine)).Returns(stubMetadata);

        var result = backlogParserWorker.MakeStubResponse(csvLine);

        result.Meta.DocumentType.ShouldBe("decision");
        result.Meta.Court.ShouldBe("ET");
        result.Meta.Date.ShouldBe("2026-07-08");
        result.Meta.Name.ShouldBe("some claimant v some respondent");
        result.Meta.Cite.ShouldBe("My NCN");
    }
}
