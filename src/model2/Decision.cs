#nullable enable

using System.Collections.Generic;

namespace UK.Gov.Legislation.Judgments.Parse;

internal class Decision : IDecision
{
    public ILine? Author { get; init; }

    public required IEnumerable<IDivision> Contents { get; init; }
}
