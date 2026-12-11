
using System.Collections.Generic;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.Legislation.Lawmaker;


public partial class LegislationParser
{

    private HContainer ParseScheduleGroupingSection(WLine line)
    {
        if (!PeekScheduleGroupingSectionHeading(line))
            return null;

        var save1 = i;
        i += 1;

        if (IsEndOfQuotedStructure(line.NormalizedContent))
            return new ScheduleGroupingSectionLeaf { Heading = line };

        List<IBlock> contents = ParseLeafContents(line);
        if (contents.Count > 0)
            return new ScheduleGroupingSectionLeaf { Heading = line, Contents = contents };

        List<IDivision> children = [];

        while (i < Body.Count)
        {
            HContainer peek = PeekGroupingProvision();
            if (peek != null && !ScheduleGroupingSection.IsValidChild(peek))
                break;

            var save = i;
            IDivision next = ParseNextBodyDivision();
            if (!ScheduleGroupingSection.IsValidChild(next))
            {
                i = save;
                break;
            }
            children.Add(next);

            if (IsEndOfQuotedStructure(next))
                break;
        }
        if (children.Count == 0)
        {
            // Two italic headings in a row, so the first becomes a section with only a heading (LCO-5196)
            if (Current() is WLine nextLine && PeekScheduleGroupingSectionHeading(nextLine))
                return new ScheduleGroupingSectionLeaf { Heading = line };
            i = save1;
            return null;
        }
        return new ScheduleGroupingSectionBranch { Heading = line, Children = children };
    }

    private bool PeekScheduleGroupingSectionHeading(WLine line)
    {
        // Schedule grouping sections only exist in secondary legislation
        if (!frames.IsSecondaryDocName())
            return false;
        if (line is WOldNumberedParagraph)
            return false;
        if (!line.IsCenterAligned())
            return false;
        if (!line.IsPartiallyItalicized())
            return false;
        if (i == Body.Count - 1)
            return false;
        return true;
    }

}
