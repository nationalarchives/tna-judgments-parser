
using System;
using System.Collections.Generic;
using System.Linq;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.Legislation.Lawmaker;


public partial class LegislationParser
{

    private HContainer ParseUnnumberedParagraph(WLine line)
    {
        if (line is WOldNumberedParagraph)
            return null;
        if (!line.IsLeftAligned())
            return null;

        i += 1;

        List<IBlock> intro = HandleParagraphs(line);

        if (IsEndOfQuotedStructure(intro))
            return new UnnumberedLeaf { Contents = intro };

        List<IDivision> children = [];

        while (i < Body.Count)
        {
            if (CurrentLineIsIndentedLessThan(line))
                break;

            var save = i;
            IDivision next = ParseNextBodyDivision();
            if (next is not Para1)
            {
                i = save;
                break;
            }
            children.Add(next);
        }
        if (children.Count == 0)
        {
            return new UnnumberedLeaf { Contents = intro };
        }
        else
        {
            return new UnnumberedBranch { Intro = intro, Children = children };
        }
    }

    /// <summary>
    /// Replaces every unnumbered paragraph that was not taken up during parsing (as an extra
    /// paragraph, closing words or blockList content) with unknownImport paragraphs, so that
    /// <c>level class="unnumberedParagraph"</c> is never output (LCO-5194).
    /// </summary>
    /// <remarks>
    /// The paragraphs are added to the preceding leaf provision or, for a first child, to the
    /// intro of the enclosing provision. Where there is neither, they become an <see cref="UnknownLevel"/>.
    /// The children of an <see cref="UnnumberedBranch"/> take its place as siblings, so it no
    /// longer changes the hierarchy of the numbered paragraphs that follow it.
    /// </remarks>
    internal static void ReplaceUnnumberedParagraphs(IList<IDivision> divisions, IList<IBlock> precedingIntro = null)
    {
        if (divisions is null)
            return;
        for (var k = 0; k < divisions.Count; k++)
        {
            IDivision division = divisions[k];
            if (division is UnnumberedBranch branch)
            {
                // Promote the children to siblings, leaving the intro and closing words
                // either side of them to be handled as unnumbered paragraphs in turn.
                List<IDivision> replacement = [new UnnumberedLeaf { Contents = branch.Intro }, .. branch.Children];
                if (branch.WrapUp?.Count > 0)
                    replacement.Add(new UnnumberedLeaf { Contents = branch.WrapUp });
                divisions.RemoveAt(k);
                for (var c = 0; c < replacement.Count; c++)
                    divisions.Insert(k + c, replacement[c]);
                division = divisions[k];
            }
            if (division is not UnnumberedLeaf unnumbered)
            {
                ReplaceUnnumberedParagraphsWithin(division);
                continue;
            }
            ReplaceUnnumberedParagraphsInBlocks(unnumbered.Contents);
            var unknown = unnumbered.Contents.Select(MarkAsUnknown).ToList();
            IList<IBlock> target = k > 0
                ? (divisions[k - 1] as Leaf)?.Contents
                : precedingIntro;
            if (target is not null && target.Count > 0 && !target.IsReadOnly)
            {
                foreach (IBlock block in unknown)
                    target.Add(block);
                divisions.RemoveAt(k);
                k -= 1;
            }
            else
            {
                divisions[k] = new UnknownLevel { Contents = unknown };
            }
        }
    }

    private static void ReplaceUnnumberedParagraphsWithin(IDivision division)
    {
        if (division is Leaf leaf)
        {
            ReplaceUnnumberedParagraphsInBlocks(leaf.Contents);
        }
        else if (division is Branch branch)
        {
            ReplaceUnnumberedParagraphsInBlocks(branch.Intro);
            ReplaceUnnumberedParagraphs(branch.Children, branch.Intro);
            ReplaceUnnumberedParagraphsInBlocks(branch.WrapUp);
        }
        else if (division is BlockQuotedStructure qs)
        {
            ReplaceUnnumberedParagraphs(qs.Contents);
        }
    }

    private static void ReplaceUnnumberedParagraphsInBlocks(IList<IBlock> blocks)
    {
        if (blocks is null)
            return;
        foreach (IBlock block in blocks)
        {
            if (block is Mod mod)
                ReplaceUnnumberedParagraphsInBlocks(mod.Contents);
            else if (block is BlockQuotedStructure qs)
                ReplaceUnnumberedParagraphs(qs.Contents);
        }
    }

    private static IBlock MarkAsUnknown(IBlock block) => block switch
    {
        WUnknownLine => block,
        WLine line => new WUnknownLine(line),
        Mod mod => new Mod { Contents = mod.Contents.Select(MarkAsUnknown).ToList() },
        _ => block,
    };

}
