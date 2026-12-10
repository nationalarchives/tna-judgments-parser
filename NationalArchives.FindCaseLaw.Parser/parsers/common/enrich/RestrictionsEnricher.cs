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

        return content == "IN CONFIDENCE"
            || content.StartsWith("This Judgment was delivered in private.");
    }

    /// <summary>
    /// Any line in a document that indicates a restriction.
    /// </summary>
    /// <param name="line"></param>
    /// <returns></returns>
    private static bool IsRestriction(WLine line)
    {
        var content = line.NormalizedContent;

        return content.StartsWith("If this Transcript is to be reported or published, there is a requirement to ")
            || content.StartsWith(
                "WARNING: reporting restrictions may apply to the contents transcribed in this document");
    }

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

        var enrichedRow = new WRow(table, firstRow.TablePropertyExceptions, firstRow.Properties,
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
