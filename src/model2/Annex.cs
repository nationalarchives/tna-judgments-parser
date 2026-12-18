#nullable enable

using System.Collections.Generic;

namespace UK.Gov.Legislation.Judgments.Parse;

internal class Annex : IAnnex
{
    public required ILine Number { get; init; }

    public required IEnumerable<IBlock> Contents { get; init; }
}
