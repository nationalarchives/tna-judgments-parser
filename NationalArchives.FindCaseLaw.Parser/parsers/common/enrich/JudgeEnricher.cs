#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UK.Gov.NationalArchives.Enrichment;

namespace UK.Gov.Legislation.Judgments.Parse;

internal sealed partial class JudgeEnricher : Enricher
{
    private const string JudicialTitle =
        @"(?:(?:the|rt|right|hon(?:ourable)?|mrs?|ms|miss|mx|dame|sir|lord|lady|(?:his|her)\s+honour)\.?\s+)*(?:(?:chief|costs|deputy|district|employment|insolvency|and|companies|court|regional|resident|senior|specialist|tribunal|upper)\s+)*(?:judge|justice|master|member|recorder|hhj)";

    private const string CounselPostnominal = @"[KQ]\.?C\.?(?!\p{L})";
    private const string HonourPostnominal = @"[CDKMO]BE(?!\p{L})";
    private const string HonourPostnominals = $@"(?:,?\s+{HonourPostnominal})*";

    private const string Bracketed = @"\([^)]*\)";
    private const string NotStartingWithSpaceOrConnector = @"(?!\s|-?\s*and(?!\p{L})|&)";
    private const string NotAConnectorLabelOrDigit = $@"(?!{Connector})[^:\d(]";
    private const string NameText = $"{NotStartingWithSpaceOrConnector}(?:{Bracketed}|{NotAConnectorLabelOrDigit})+?";
    private const string Name = $@"(?:(?<{TitleMatchGroup}>{JudicialTitle})\s+)?{NameText}";

    private const string President = @"(?:vice[-\s]|deputy\s+)?(?:chamber\s+)?president";
    private const string Member = @"(?:specialist\s+)?(?:tribunal\s+)?member";
    private const string PresidentOrMember = $"{President}|{Member}";
    private const string JudgeOrMember = @"(?:specialist\s+)?(?:tribunal\s+)?(?:judge|member)";
    private const string PlaceName = @"[\p{L}\s’'-]";
    private const string FollowedByEndOfRole = @"(?=\s*(?:[,.;()\[]|-?\s*(?:and|&)(?!\p{L})|$))";
    private const string PresidentRole = $@",\s*{President}{FollowedByEndOfRole}";
    private const string MemberRole = $@"(?:,\s*{Member}|\s+specialist\s+member){FollowedByEndOfRole}";

    private const string ParenthesisedRole =
        $@",?\s*\((?:{President}|specialist\s+member|{JudgeOrMember}\s+of\s+the)[^)]*\)";

    private const string AndRestOfChamberName = @"\s+(?:and|&)\s+\p{L}+\s+(?:chamber|tribunal|courts?|division)(?!\p{L})";

    private const string TribunalRole =
        $@"(?:,\s*(?:{JudgeOrMember}|{President})|\s+{JudgeOrMember})\s+of\s+the\s+(?:(?!\s+{JudgeOrMember}\s+of(?!\p{{L}})){PlaceName})*?\p{{L}}(?!\p{{L}})(?!{AndRestOfChamberName})(?:,\s*\p{{L}}+\s+division|\s*\(\s*\p{{L}}+\s+division\s*\))?";

    private const string CourtRole = @",?\s+of\s+the\s+(?:(?!Courts?(?!\p{L}))[\p{L}\s])+?Courts?(?!\p{L})";
    private const string RecorderRole = $@",\s*{RecorderOfAPlace}";

    private const string Role =
        $"(?:{PresidentRole}|{MemberRole}|{ParenthesisedRole}|{TribunalRole}|{CourtRole}|{RecorderRole})";

    private const string SittingAs = @",?\s+sitting\s+as(?!\p{L}).*|,?\s*\(sitting\s+as(?!\p{L})[^)]*\)";

    private const string CounselJudge =
        $@"{Name}{HonourPostnominals},?\s+(?<{CounselMatchGroup}>{CounselPostnominal}){HonourPostnominals}(?<{RoleMatchGroup}>{Role})*";

    private const string OtherJudge =
        $"{Name}{HonourPostnominals}(?<{RoleMatchGroup}>{Role})*(?<{RoleMatchGroup}>{SittingAs})?";

    private const string Judge = $"(?<{JudgeMatchGroup}>{CounselJudge}|{OtherJudge})";

    private const string Connector = @"\s*,\s*(?:(?:and|&)\s+)?|\s+-?\s*(?:and|&)\s*-?\s+";
    private const string TrailingConnector = @"(?:\s*,\s*|\s+)(?:and|&)";
    private const string RoleLabel = $@"\s*:\s*{JudgeOrMember}\s+of\s+the\s+.+";
    private const string Trail = $@"(?:{TrailingConnector}|{RoleLabel}|{SittingAs})?\s*[.,;]?";

    private const string NotARole =
        $@"(?!(?:{PresidentOrMember}){FollowedByEndOfRole}|(?:{JudgeOrMember}|{President})\s+of\s+the(?!\p{{L}})|(?:the\s+)?recorder\s+of(?!\p{{L}})|sitting\s+as(?!\p{{L}}))";
    private const string Judges = $"{Judge}(?:(?:{Connector}){NotARole}{Judge})*{Trail}";
    private const string Reference = @"\[[^\]]*\]";

    private const string LabelBeforeName = $@"(?:{PresidentOrMember}|{JudgeOrMember}\s+of\s+the\s+{PlaceName}+?)\s*:\s*";

    private const string Heading =
        @"^\s*(?:b\s*e\s*t\s*w\s*e\s*e\s*n|decided|heard|hearing|judgment|representation|in\s+the\s+matter\s+of|on\s*:)(?!\p{L})";

    private const string CrownParty =
        @"^\s*(?:regina|rex|v\.?)\s*$|^\s*(?:r\s*\(\s*|the\s+(?:queen|king)\s+)(?:on\s+the\s+application\s+of)";

    private const string PartyRole =
        @"(?<!\p{L})(?:appellants?|applicants?|claimants?|defendants?|respondents?|petitioners?|interested\s+part(?:y|ies))(?!\p{L})";

    private const string Representation =
        @"(?<!\p{L})(?:represented\s+by|instructed\s+by|counsel|representation)(?!\p{L})";

    private const string Rule = @"^(?!\s*&\s*$)\P{L}*$";

    private const string JudgeMatchGroup = "judge";
    private const string TitleMatchGroup = "title";
    private const string RoleMatchGroup = "role";
    private const string CounselMatchGroup = "counsel";
    private const string RecorderOfAPlace =
        $@"(?:the\s+)?recorder\s+of\s+\p{{L}}{PlaceName}*?(?!\s+(?:and|&)\s+\p{{L}}+{FollowedByEndOfRole})";
    private const string JudgeMemberOfTheCourt = $@"{JudgeOrMember}\s+of\s+the\s+{PlaceName}+?(?:tribunal|courts?|chamber|division)";

    // These regexes are compiled instead of the best practice [GeneratedRegex] because it was tying up dotnet format in
    // the precommit hooks for the IDE0059 code style analysis for minutes regardless of whether or not this file had
    // changed. We couldn't find any other way to decrease the linting time.
    private static readonly Regex IntroductionLine = new(
        $@"^\s*(?:b\s*e\s*f\s*o\s*r\s*e|decided\s+by)(?!\p{{L}})(?!(?!\s+{JudicialTitle}\s+)\s+the(?!\p{{L}}))\s*:?\s*(?:{Judges})?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex JudgesLine = new(
        $@"^\s*(?:{LabelBeforeName})?(?:\(\s*{Judges}\s*\)|{Judges})(?:\s*{Reference})?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [GeneratedRegex(@"^\s*\(?\s*(?:sitting\s+(?:as|at)|(?:vice[-\s]|deputy\s+)?president\s+of)(?!\p{L})",
        RegexOptions.IgnoreCase)]
    private static partial Regex RoleLine();

    [GeneratedRegex($@"^\s*\(?\s*(?:{JudgeMemberOfTheCourt}|{RecorderOfAPlace}|{PresidentOrMember})\s*\)?\s*,?\s*$",
        RegexOptions.IgnoreCase)]
    private static partial Regex OfficeLine();

    [GeneratedRegex($"{Heading}|{CrownParty}|{PartyRole}|{Rule}", RegexOptions.IgnoreCase)]
    private static partial Regex EndOfJudges();

    [GeneratedRegex(Representation, RegexOptions.IgnoreCase)]
    private static partial Regex RepresentationLine();

    [GeneratedRegex(@"^\s*on\s+appeal\s+from(?!\p{L})", RegexOptions.IgnoreCase)]
    private static partial Regex CourtAppealedFrom();

    private enum Stage
    {
        LookingForJudgesWithoutIntroduction,
        LookingForJudgesAfterTheParties,
        LookingForJudgesAheadOfIntroduction,
        LookingForIntroduction,
        ReadingJudges,
        Finished
    }

    internal override IEnumerable<IBlock> Enrich(IEnumerable<IBlock> blocks)
    {
        var header = blocks.ToList();
        var stage = HasIntroduction(header)
            ? Stage.LookingForJudgesAheadOfIntroduction
            : Stage.LookingForJudgesWithoutIntroduction;
        var enriched = new List<IBlock>();
        foreach (var block in header)
        {
            if (stage != Stage.Finished && block is WLine line)
            {
                enriched.Add(EnrichLine(line, ref stage));
            }
            else if (stage != Stage.Finished && block is WTable)
            {
                enriched.Add(block);
            }
            else
            {
                stage = Stage.Finished;
                enriched.Add(block);
            }
        }

        return enriched;
    }

    private static bool HasIntroduction(IEnumerable<IBlock> blocks)
    {
        return blocks.TakeWhile(block => block is WLine or WTable)
                     .OfType<WLine>()
                     .SelectMany(SegmentTexts)
                     .Any(IntroductionLine.IsMatch);
    }

    private static bool IsRoleLine(string text)
    {
        return RoleLine().IsMatch(text) || OfficeLine().IsMatch(text);
    }

    private static string[] SegmentTexts(WLine line)
    {
        return string.Concat(line.Contents.Select(inline => inline is WLineBreak ? "\n" : IInline.GetText(inline)))
                     .Split('\n');
    }

    protected override IEnumerable<IInline> Enrich(IEnumerable<IInline> line)
    {
        throw new NotSupportedException("Judges can only be found by reading the header from the start");
    }

    private static WLine EnrichLine(WLine line, ref Stage stage)
    {
        var contents = line.Contents.ToArray();
        var enriched = new List<IInline>();
        var segment = new List<IInline>();
        foreach (var inline in contents)
        {
            if (inline is not WLineBreak)
            {
                segment.Add(inline);
                continue;
            }

            enriched.AddRange(EnrichSegment(segment, ref stage));
            enriched.Add(inline);
            segment = [];
        }

        enriched.AddRange(EnrichSegment(segment, ref stage));
        return enriched.SequenceEqual(contents) ? line : WLine.Make(line, enriched);
    }

    private static IEnumerable<IInline> EnrichSegment(List<IInline> segment, ref Stage stage)
    {
        var text = string.Concat(segment.Select(IInline.GetText));
        return !string.IsNullOrWhiteSpace(text) && TryFindJudges(text, ref stage, out var judges)
            ? MarkUpJudges(segment, judges)
            : segment;
    }

    private static bool TryFindJudges(string text, ref Stage stage, out Match judges)
    {
        judges = Match.Empty;

        return stage switch
        {
            Stage.LookingForJudgesWithoutIntroduction or Stage.LookingForJudgesAfterTheParties =>
                TryLookForJudgesWithoutIntroduction(text, ref stage, out judges),
            Stage.LookingForJudgesAheadOfIntroduction => TryLookForJudgesAheadOfIntroduction(text, ref stage,
                out judges),
            Stage.LookingForIntroduction => TryLookForIntroduction(text, ref stage, out judges),
            Stage.ReadingJudges => TryReadJudges(text, ref stage, out judges),
            _ => false
        };
    }

    private static bool TryLookForJudgesWithoutIntroduction(string text, ref Stage stage, out Match judges)
    {
        judges = Match.Empty;
        if (RepresentationLine().IsMatch(text) || CourtAppealedFrom().IsMatch(text))
        {
            stage = Stage.Finished;
            return false;
        }

        if (EndOfJudges().IsMatch(text))
        {
            stage = Stage.LookingForJudgesAfterTheParties;
            return false;
        }

        var includeCounsel = stage == Stage.LookingForJudgesWithoutIntroduction;
        return TryFindUnmistakableJudge(text, includeCounsel, out judges);
    }

    private static bool TryLookForJudgesAheadOfIntroduction(string text, ref Stage stage, out Match judges)
    {
        if (IntroductionLine.IsMatch(text))
        {
            return TryLookForIntroduction(text, ref stage, out judges);
        }

        if (!EndOfJudges().IsMatch(text) && !CourtAppealedFrom().IsMatch(text))
        {
            return TryFindUnmistakableJudge(text, true, out judges);
        }

        stage = Stage.LookingForIntroduction;
        judges = Match.Empty;
        return false;
    }

    private static bool TryLookForIntroduction(string text, ref Stage stage, out Match judges)
    {
        var introduction = IntroductionLine.Match(text);
        if (introduction.Success)
        {
            stage = Stage.ReadingJudges;
        }

        judges = introduction.Groups[JudgeMatchGroup].Success ? introduction : Match.Empty;
        return judges.Success;
    }

    private static bool TryReadJudges(string text, ref Stage stage, out Match judges)
    {
        judges = Match.Empty;
        if (EndOfJudges().IsMatch(text))
        {
            stage = Stage.Finished;
            return false;
        }

        if (IsRoleLine(text))
        {
            return false;
        }

        judges = JudgesLine.Match(text);
        return judges.Success;
    }

    private static bool TryFindUnmistakableJudge(string text, bool includeCounsel, out Match judges)
    {
        var match = IsRoleLine(text) ? Match.Empty : JudgesLine.Match(text);
        judges = match.Success && EveryJudgeHasMarker(match, includeCounsel) ? match : Match.Empty;
        return judges.Success;
    }

    private static bool EveryJudgeHasMarker(Match match, bool includeCounsel)
    {
        var markers = match.Groups[TitleMatchGroup].Captures
                           .Concat(match.Groups[RoleMatchGroup].Captures)
                           .Concat(includeCounsel ? match.Groups[CounselMatchGroup].Captures : [])
                           .ToArray();

        return match.Groups[JudgeMatchGroup].Captures.All(judge => markers.Any(marker => marker.Index >= judge.Index
            && marker.Index + marker.Length <= judge.Index + judge.Length));
    }

    private static IEnumerable<IInline> MarkUpJudges(List<IInline> segment, Match match)
    {
        if (!segment.All(IsPlainTextOrTab))
        {
            return segment;
        }

        var enriched = segment.ToArray();
        foreach (var judge in match.Groups[JudgeMatchGroup].Captures.Reverse())
        {
            enriched = EnrichFromBeginning.Enrich(enriched, judge.Index, judge.Index + judge.Length, MakeJudge);
        }

        return enriched;
    }

    private static bool IsPlainTextOrTab(IInline inline)
    {
        return inline is ITab || inline.GetType() == typeof(WText);
    }

    private static WJudge MakeJudge(IList<IInline> inlines)
    {
        return new WJudge(IInline.ToString(inlines), inlines.OfType<WText>().First().properties);
    }
}
