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
        var isTopLevel = true;
        foreach (var block in blocks)
        {
            if (TryEnrichBlock(block, isTopLevel, out var restriction))
            {
                enrichedBlocks.Add(restriction);
                found = true;
            }
            else
            {
                enrichedBlocks.Add(block);
                isTopLevel = false;
            }
        }

        if (found)
        {
            return enrichedBlocks;
        }

        return blocks;
    }

    internal static bool TryEnrichBlock(IBlock block, bool isTopLevel,
        [NotNullWhen(true)] out IBlock? enrichedWithRestriction)
    {
        switch (block)
        {
            case WLine line when IsRestriction(line) || (isTopLevel && IsTopRestriction(line)):
                {
                    enrichedWithRestriction = new WRestriction(line);
                    return true;
                }
            case WTable table when TryEnrichTableWithRestriction(table, out var enrichedTable):
                {
                    enrichedWithRestriction = enrichedTable;
                    return true;
                }
            default:
                {
                    enrichedWithRestriction = null;
                    return false;
                }
        }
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
        var visibleText = line.Contents.OfType<IFormattedText>()
                              .Where(text => !string.IsNullOrWhiteSpace(text.Text))
                              .ToArray();

        return visibleText.Length > 0 && visibleText.All(IsRed);
    }

    private static bool IsRed(IFormattedText text)
    {
        var colour = text.GetCSSStyles(null).GetValueOrDefault("color");

        return colour is not null && RedRegex().IsMatch(colour);
    }

    [GeneratedRegex("^(?:red|#?[1-9A-F][0-9A-F]0{4})$", RegexOptions.IgnoreCase)]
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
