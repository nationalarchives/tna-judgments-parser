#nullable enable

using System;
using System.Collections.Generic;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.NationalArchives.Enrichment;

namespace UK.Gov.NationalArchives.CaseLaw.UKSC;

internal class OnAppealFromRefEnricher(ICaseLawRef caseLawRef) : Enricher
{
    private const string Pattern = @"On\sappeal\sfrom:\s(\[\d{4}\]\sEWCA\s(Civ|Crim)\s\d+)$";

    private bool found;

    protected override WLine Enrich(WLine line)
    {
        if (found || !line.NormalizedContent.Contains("On appeal from:"))
        {
            return line;
        }

        var enriched = caseLawRef.Enrich(line, Pattern);
        found = !ReferenceEquals(enriched, line);
        return enriched;
    }

    protected override IEnumerable<IInline> Enrich(IEnumerable<IInline> line)
    {
        throw new NotImplementedException();
    }
}
