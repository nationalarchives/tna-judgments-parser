#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;

namespace UK.Gov.Legislation.Judgments.Parse;

internal partial class RestrictionsEnricher : Enricher
{
    internal override IEnumerable<IBlock> Enrich(IEnumerable<IBlock> blocks)
    {
        var enrichedBlocks = new List<IBlock>();
        var found = false;
        var skipped = false;
        foreach (var block in blocks)
        {
            switch (block)
            {
                case WLine line when IsRestriction(line) || (!skipped && IsTopRestriction(line)):
                    {
                        found = true;
                        var restriction = new WRestriction(line);
                        enrichedBlocks.Add(restriction);
                        break;
                    }
                case WTable table when TryEnrichTableWithRestriction(table, out var enrichedTable):
                    {
                        found = true;
                        enrichedBlocks.Add(enrichedTable);
                        break;
                    }
                default:
                    enrichedBlocks.Add(block);
                    skipped = true;
                    break;
            }
        }

        if (found)
        {
            return enrichedBlocks;
        }

        return blocks;
    }

    /// <summary>
    /// The first line in a document has a wider range of ways to indicate a restriction.
    /// </summary>
    /// <param name="line"></param>
    /// <returns></returns>
    private static bool IsTopRestriction(WLine line)
    {
        if (line.Style == "CourtOrder" || IsRed(line))
        {
            return true;
        }

        var content = line.NormalizedContent;

        return InConfidenceRegex().IsMatch(content)
            || DeliveredInPrivateRegex().IsMatch(content)
            || ReportingRestrictionsApplyRegex().IsMatch(content);
    }

    [GeneratedRegex(@"^In\s*Confidence$", RegexOptions.IgnoreCase)]
    private static partial Regex InConfidenceRegex();

    [GeneratedRegex(@"^This\s*Judgment\s*was\s*delivered\s*in\s*private\.", RegexOptions.IgnoreCase)]
    private static partial Regex DeliveredInPrivateRegex();

    [GeneratedRegex(@"^Reporting\s*Restrictions\s*Apply", RegexOptions.IgnoreCase)]
    private static partial Regex ReportingRestrictionsApplyRegex();

    /// <summary>
    /// Any line in a document that indicates a restriction.
    /// </summary>
    /// <param name="line"></param>
    /// <returns></returns>
    private static bool IsRestriction(WLine line)
    {
        var content = line.NormalizedContent;

        return TranscriptWarningRegex().IsMatch(content)
            || ReportingRestrictionsWarningRegex().IsMatch(content);
    }

    [GeneratedRegex(
        @"^If\s*this\s*Transcript\s*is\s*to\s*be\s*reported\s*or\s*published,\s*there\s*is\s*a\s*requirement\s*to\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex TranscriptWarningRegex();

    [GeneratedRegex(
        @"^WARNING:\s*reporting\s*restrictions\s*may\s*apply\s*to\s*the\s*contents\s*transcribed\s*in\s*this\s*document",
        RegexOptions.IgnoreCase)]
    private static partial Regex ReportingRestrictionsWarningRegex();

    private static bool IsRed(WLine line)
    {
        var lineCssStyles = ((ILine)line).GetCSSStyles();
        if (ContainsRedStyle(lineCssStyles))
        {
            return true;
        }

        if (line.Contents.ToArray() is [IFormattedText text] && ContainsRedStyle(text.GetCSSStyles(null)))
        {
            return true;
        }

        return false;
    }

    private static bool ContainsRedStyle(Dictionary<string, string> cssStyles)
    {
        var colour = cssStyles.GetValueOrDefault("color");

        return colour is not null && RedRegex().IsMatch(colour);
    }

    [GeneratedRegex("^(?:red|[1-9A-F][0-9A-F]0{4})$", RegexOptions.IgnoreCase)]
    private static partial Regex RedRegex();

    private static bool TryEnrichTableWithRestriction(WTable table, [NotNullWhen(true)] out WTable? enrichedTable)
    {
        var firstRow = table.TypedRows.FirstOrDefault();
        var firstCell = firstRow?.TypedCells.FirstOrDefault();
        var firstCellContents = firstCell?.Contents?.ToArray();
        if (firstCellContents?.FirstOrDefault() is not WLine firstLine || !IsRestriction(firstLine))
        {
            enrichedTable = null;
            return false;
        }

        var enrichedCell = new WCell(firstCell!.Row, firstCell.Props,
            [new WRestriction(firstLine), .. firstCellContents[1..]]);

        var enrichedRow = new WRow(table, firstRow!.TablePropertyExceptions, firstRow.Properties,
            [enrichedCell, .. firstRow.TypedCells[1..]]);

        enrichedTable = new WTable(table.Main, table.Properties, table.Grid,
            [enrichedRow, .. table.TypedRows[1..]]);

        return true;
    }

    protected override IEnumerable<IInline> Enrich(IEnumerable<IInline> line)
    {
        throw new NotSupportedException();
    }
}
