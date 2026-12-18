#nullable enable

using System;
using System.Collections.Generic;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.NationalArchives.Enrichment;

namespace UK.Gov.NationalArchives.CaseLaw.UKSC;

internal class OnAppealFromRefEnricher(ICaseLawRef caseLawRef) : Enricher
{
    private const string Pattern = @"On\s+appeal\s+from:\s+(\[\d{4}\]\s+EWCA\s+(Civ|Crim)\s+\d+)$";

    private bool found;

    protected override WLine Enrich(WLine line)
    {
        if (found || !line.NormalizedContent.Contains("On appeal from:", StringComparison.OrdinalIgnoreCase))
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
