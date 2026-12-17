#nullable enable

using System.Collections.Generic;

using UK.Gov.Legislation.Judgments;
using UK.Gov.NationalArchives.CaseLaw.Model;

using Party = UK.Gov.NationalArchives.CaseLaw.Model.Party;

namespace UK.Gov.NationalArchives.Judgments.Api;

internal record MetaWrapper : IOutsideMetadata
{
    public required string? ShortUriComponent { get; init; }

    public required bool UriTrumps { get; init; }

    public required Court? Court { get; init; }

    public required List<string> JurisdictionShortNames { get; init; }

    public required int? Year { get; init; }

    public required int? Number { get; init; }

    public required string? Cite { get; init; }

    public required string? Date { get; init; }

    public required string? Name { get; init; }

    public required bool NameTrumps { get; init; }

    public required IEnumerable<IExternalAttachment>? Attachments { get; init; }

    public required string? SourceFormat { get; init; }

    public required List<string> CaseNumbers { get; init; }

    public required List<Party> Parties { get; init; }

    public required List<ICategory> Categories { get; init; }

    public required string? WebArchivingLink { get; init; }
}
