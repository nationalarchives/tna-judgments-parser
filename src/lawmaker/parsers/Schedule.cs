
#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.Legislation.Lawmaker;


public partial class LegislationParser
{

    private bool PeekSchedule(WLine line)
    {
        if (line is WOldNumberedParagraph)
            return false;
        DocName docname = frames.CurrentDocName;
        if (!docname.IsWelshSecondary() && !line.IsCenterAligned())
            return false;
        if (i > Body.Count - 2)
            return false;
        var numberText = GetScheduleNumber(line, true);
        if (!LanguageService.IsMatch(numberText, Schedule.NumberPatterns))
            return false;
        return true;
    }

    private HContainer? ParseSchedule(WLine line)
    {
        var save = i;

        if (!PeekSchedule(line))
            return null;

        HContainer schedule;
        IFormattedText number;
        IFormattedText referenceNote;
        WLine? heading;
        if (ParseScheduleHeader(line) is var result && result.HasValue)
            (number, referenceNote, heading) = result.Value;
        else
            return null;

        frames.PushScheduleContext();
        var scheduleBodyStartLine = (WLine)Body[i - 1];
        List<IBlock> contents = ParseLeafContents(scheduleBodyStartLine);
        if (contents.Count > 0 && ParseScheduleBranchChildrenAfterIntro() is { Count: > 0 } childrenAfterIntro)
            schedule = new ScheduleBranch { Number = number, Heading = heading, ReferenceNote = referenceNote, Intro = contents, Children = childrenAfterIntro };
        else if (contents.Count > 0)
            schedule = new ScheduleLeaf { Number = number, Heading = heading, ReferenceNote = referenceNote, Contents = contents };
        else
        {
            List<IDivision> children = ParseScheduleBranchChildren();
            // A ScheduleBranch must have at least 1 child.
            if (children.Count == 0)
            {
                i = save;
                return null;
            }
            schedule = new ScheduleBranch { Number = number, Heading = heading, ReferenceNote = referenceNote, Children = children };
        }
        frames.Pop();

        // If not in a quoted structure and not in Schedule context,
        // we need to wrap the parsed Schedule and any additional ones in a 'Schedules' hContainer with no heading
        if (quoteDepth == 0 && !frames.IsScheduleContext())
        {
            var save1 = i;
            List<IDivision> children = ParseSchedulesChildren();
            if (children.Count > 0)
                children = children.Prepend(schedule).ToList();
            else
            {
                i = save1;
                children = [schedule];
            }

            return new Schedules { Number = null, Heading = null, Children = children };
        }
        return schedule;
    }

    /// <summary>
    /// Returns the number, reference note, and heading of the <c>Schedule</c> starting at <paramref name="line"/>.
    /// Or <c>null</c> if unsuccessful.
    /// </summary>
    /// <param name="line">The first line of the schedule.</param>
    /// <returns>A tuple containing the number, reference note, and heading of the <c>Schedule</c>.</returns>
    internal (IFormattedText number, IFormattedText referenceNote, WLine? heading)? ParseScheduleHeader(WLine line)
    {

        // Handle number
        WLine numberLine = line;
        var numberText = GetScheduleNumber(numberLine, false);
        IFormattedText number = new WText(numberText, null);

        IBlock line2 = Body[i + 1];
        // line2 may be a WLine or WTable
        if (line2 is not WLine && line2 is not WTable)
            return null;

        // Number can optionally be followed by a reference note and/or heading.
        WLine? heading = null;
        WLine? referenceNoteLine = null;
        if (line2 is WLine && IsScheduleReferenceNote((WLine)line2))
        {
            if (Body[i + 2] is not WLine line3)
                return null;
            referenceNoteLine = (WLine)line2;
            heading = line3;
            i += 3;
        }
        else if (line2 is WLine)
        {
            referenceNoteLine = null;
            heading = (WLine)line2;
            i += 2;
        }
        else
            i += 1;

        // There might not be a Schedule heading
        // If the line isn't center aligned or it matches a Part's num then this Schedule does not have a heading
        if (heading is not null && (!heading.IsCenterAligned() || LanguageService.IsMatch(heading.TextContent, SchedulePart.NumberPatterns)))
        {
            heading = null;
            i -= 1;
        }

        // SI and UK bill documents occasionally have schedule reference notes on the same line as the schedule number
        // (separated by one or more tab characters) as opposed to having their own distinct line.
        string referenceNoteText;
        if (referenceNoteLine is null && (frames.IsSecondaryDocName() || frames.CurrentDocName.IsUKPrimary()))
            referenceNoteText = GetRightTabbedText(numberLine);
        else
            referenceNoteText = referenceNoteLine?.NormalizedContent ?? "";
        IFormattedText referenceNote = new WText(referenceNoteText, null);

        return (number, referenceNote, heading);
    }

    /// <summary>
    /// Parses and returns a list of child divisions belonging to the <c>ScheduleBranch</c>.
    /// </summary>
    /// <returns>A list of child divisions belonging to the <c>ScheduleBranch</c></returns>
    internal List<IDivision> ParseScheduleBranchChildren()
    {
        List<IDivision> children = [];
        while (i < Body.Count)
        {
            HContainer peek = PeekGroupingProvision();
            if (peek != null && !Schedule.IsValidChild(peek))
                break;

            var save = i;
            IDivision next = ParseNextBodyDivision();
            if (!Schedule.IsValidChild(next))
            {
                i = save;
                break;
            }
            children.Add(next);

            if (IsEndOfQuotedStructure(next))
                break;
        }
        return children;
    }

    /// <summary>
    /// When a schedule's opening content is followed immediately by a grouping provision
    /// (such as an italic heading or a Part), parses the groupings that follow so the
    /// opening content can become the schedule's intro (LCO-5196).
    /// </summary>
    /// <returns>The child divisions, or an empty list if no grouping follows the content.</returns>
    private List<IDivision> ParseScheduleBranchChildrenAfterIntro()
    {
        HContainer? peek = PeekGroupingProvision();
        if (peek is null || !Schedule.IsValidChild(peek))
            return [];
        var save = i;
        List<IDivision> children = ParseScheduleBranchChildren();
        if (children.Count == 0)
            i = save;
        return children;
    }

    /// <summary>
    /// Obtains and formats the <c>Schedule</c> number from the given <paramref name="line"/>.
    /// </summary>
    /// <param name="line">The line from which to obtain the <c>Schedule</c> number.</param>
    /// <param name="ignoreQuotedStructureStart">
    /// Whether to strip the quoted structure start pattern (if present) from the beginning of the number.
    /// </param>
    /// <returns>The formatted <c>Schedule</c> number.</returns>
    private string GetScheduleNumber(WLine line, bool ignoreQuotedStructureStart)
    {
        var number = frames.IsSecondaryDocName() ? IgnoreRightTabbedText(line) : line.NormalizedContent;
        if (ignoreQuotedStructureStart)
            number = IgnoreQuotedStructureStart(number, quoteDepth);
        return Regex.Replace(number, @"SCHEDULE", "Schedule", RegexOptions.IgnoreCase);
    }


    /// <summary>
    /// Determines whether the given <paramref name="line"/> represents a <c>Schedule</c> reference note.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>Whether <paramref name="line"/> represents a <c>Schedule</c> reference note.</returns>
    private bool IsScheduleReferenceNote(WLine line)
    {
        if (docName.IsScottishPrimary() || docName.IsWelshPrimary())
        {
            // Reference notes in SP and SC Bills/Acts are centre aligned and italic
            if (line.IsCenterAligned() && line.IsAllItalicized())
                return true;
            // or begin with "(introduced by"
            StringComparison ignoreCase = StringComparison.CurrentCultureIgnoreCase;
            if (line.NormalizedContent.StartsWith("(introduced by", ignoreCase))
                return true;
        }
        else
            return IsRightAligned(line);
        return false;
    }

}
