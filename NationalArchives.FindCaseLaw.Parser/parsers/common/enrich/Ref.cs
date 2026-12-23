#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.NationalArchives.Enrichment;

internal interface ICaseLawRef
{
    WLine Enrich(WLine raw, string pattern);
    IEnumerable<IInline> Enrich(IEnumerable<IInline> raw, string pattern);
}

internal partial class CaseLawRef(ICitations citations) : ICaseLawRef
{
    [GeneratedRegex(@"^\[(?<year>\d{4})\]\sEWCA\s(?<division>Civ|Crim)\s(?<number>\d+)$")]
    private static partial Regex EwcaNcn();

    [GeneratedRegex(@"^\[(?<year>\d{4})\]\sEWFC\s(?<number>\d+)(?<b>\s\(B\))?$")]
    private static partial Regex EwfcNcn();

    private static WRef MakeRef(IList<IInline> inlines, string normalized)
    {
        return new WRef(IInline.ToString(inlines), inlines.OfType<WText>().First().properties)
        {
            Href = $"https://caselaw.nationalarchives.gov.uk/{MakeUriComponent(normalized)}",
            Canonical = normalized,
            IsNeutral = true,
            Type = RefType.Case
        };
    }

    public WLine Enrich(WLine raw, string pattern)
    {
        var contents = raw.Contents;
        var enriched = Enrich(contents, pattern);
        return ReferenceEquals(enriched, contents) ? raw : WLine.Make(raw, enriched);
    }

    public IEnumerable<IInline> Enrich(IEnumerable<IInline> raw, string pattern)
    {
        var inlines = raw.ToArray();
        var match = Regex.Match(IInline.ToString(inlines), pattern, RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return raw;
        }

        var group = match.Groups[1];
        var groupEnd = group.Index + group.Length;
        if (!IsAllText(inlines, group.Index, groupEnd))
        {
            return raw;
        }

        var normalized = citations.Normalize(group.Value);
        if (normalized is null)
        {
            return raw;
        }

        return EnrichFromBeginning.Enrich(inlines, group.Index, groupEnd, ncn => MakeRef(ncn, normalized));
    }

    private static bool IsAllText(IInline[] inlines, int start, int end)
    {
        var position = 0;
        foreach (var inline in inlines)
        {
            var length = IInline.GetText(inline).Length;
            if (position < end && position + length > start && inline is not WText)
            {
                return false;
            }

            position += length;
        }

        return true;
    }

    /// <summary>Only for the EWCA and EWFC citations that these links are made for</summary>
    internal static string MakeUriComponent(string normalizedNcn)
    {
        var ewca = EwcaNcn().Match(normalizedNcn);
        if (ewca.Success)
        {
            var division = ewca.Groups["division"].Value.ToLowerInvariant();
            return $"ewca/{division}/{ewca.Groups["year"].Value}/{ewca.Groups["number"].Value}";
        }

        var ewfc = EwfcNcn().Match(normalizedNcn);
        if (ewfc.Success)
        {
            var court = ewfc.Groups["b"].Success ? "ewfc/b" : "ewfc";
            return $"{court}/{ewfc.Groups["year"].Value}/{ewfc.Groups["number"].Value}";
        }

        throw new ArgumentException($"\"{normalizedNcn}\" is not a EWCA or EWFC citation", nameof(normalizedNcn));
    }
}
