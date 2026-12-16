
using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

namespace UK.Gov.Legislation.Lawmaker
{

    /// <summary>
    /// A formula: a paragraph consisting solely of a maths equation (and optionally the
    /// "where—" line which introduces the explanation of its variables).
    /// Marked up as an hcontainer named "formula".
    /// </summary>
    internal interface Formula : IDivision { }

    internal class FormulaLeaf : Leaf, Formula
    {

        public override string Name { get; internal init; } = "formula";

        public override string Class => null;

    }

    /// <summary>
    /// A block which holds a single maths equation.
    /// </summary>
    internal class FormulaBlock(IMath math) : IBlock
    {

        public IMath Math { get; } = math;

    }

}
