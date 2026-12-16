#nullable enable

using System.Collections.Generic;

using UK.Gov.Legislation.Judgments;
using UK.Gov.NationalArchives.CaseLaw.Model;

using Party = UK.Gov.NationalArchives.CaseLaw.Model.Party;

namespace Backlog.Src;

internal record StubMetadata
{
    internal JudgmentType Type { get; init; }

    public required Court Court { get; init; }

    public IEnumerable<IDocJurisdiction> Jurisdictions { get; init; } = [];

    public int? Year { get; init; }

    public int? Number { get; init; }

    public string? Cite { get; init; }

    public required INamedDate Date { get; init; }

    public required string Name { get; init; }

    public List<string> CaseNumbers { get; init; } = [];

    public List<Party> Parties { get; init; } = [];

    public required string SourceFormat { get; init; }

    public List<ICategory> Categories { get; init; } = [];

    public string? WebArchivingLink { get; init; }
}
