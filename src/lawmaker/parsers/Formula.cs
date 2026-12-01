
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.Legislation.Lawmaker
{

    public partial class LegislationParser
    {

        // Matches a "where—" line. Word documents often insert a word joiner (U+2060)
        // before the dash, so that is allowed for.
        private static readonly Regex FormulaWherePattern =
            new(@"^\s*where[\s⁠]*[—–-]\s*$", RegexOptions.IgnoreCase);

        /// <summary>
        /// Returns the equation if <paramref name="line"/> consists of nothing but a single
        /// maths equation (ignoring empty inlines). Otherwise, returns null.
        /// </summary>
        private static IMath GetMathOnly(WLine line)
        {
            if (line is WOldNumberedParagraph)
                return null;
            List<IInline> contents = line.Contents.Where(inline => !IInline.IsEmpty(inline)).ToList();
            if (contents.Count == 1 && contents[0] is IMath math)
                return math;
            return null;
        }

        private bool PeekFormulaWhere(IBlock block)
        {
            if (block is not WLine line)
                return false;
            if (line is WOldNumberedParagraph)
                return false;
            if (!line.IsLeftAligned())
                return false;
            return FormulaWherePattern.IsMatch(line.NormalizedContent);
        }

        /// <summary>
        /// Whether <paramref name="block"/> is a numbered paragraph with a valid Para1 number, e.g. "(a)".
        /// </summary>
        private bool PeekPara1Number(IBlock block)
        {
            if (block is not WOldNumberedParagraph np)
                return false;
            return Para1.IsValidNumber(IgnoreQuotedStructureStart(np.Number.Text, quoteDepth));
        }

        /// <summary>
        /// Parses a formula: a paragraph containing only a maths equation, optionally
        /// followed by the "where—" line which introduces the variables of the equation.
        /// </summary>
        /// <remarks>
        /// Only a Para1 or a BlockList may follow the "where—" line:
        /// <list type="bullet">
        /// <item>If it is followed by Para1s, the "where—" line is kept as a paragraph, and the
        /// Para1s are left for the parent provision to parse as its children.</item>
        /// <item>If it is followed by (indented) list items, the "where—" line becomes the
        /// introduction of a <c>BlockList</c> containing those items.</item>
        /// </list>
        /// The result is either marked up as an hcontainer of its own, or, when it follows a paragraph
        /// of a provision, absorbed into that provision's intro/content (see <c>GetExtraParagraph</c>).
        /// </remarks>
        private HContainer ParseFormula(WLine line)
        {
            IMath math = GetMathOnly(line);
            if (math is null)
                return null;

            i += 1;

            List<IBlock> contents = [new FormulaBlock(math)];

            if (i < Body.Count && PeekFormulaWhere(Current()))
            {
                if (!PeekPara1Number(Peek(1)) && Match(BlockList.Parse) is BlockList blockList)
                {
                    contents.Add(blockList);
                }
                else
                {
                    contents.Add(Current());
                    i += 1;
                }
            }

            return new FormulaLeaf { Contents = contents };
        }

    }

}
