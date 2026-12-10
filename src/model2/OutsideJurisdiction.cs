#nullable enable
using System;
using System.Collections.Generic;

namespace UK.Gov.Legislation.Judgments.Parse;

internal class OutsideJurisdiction : IDocJurisdiction
{
    public IEnumerable<IInline> Contents => throw new NotSupportedException();
    public string Id => throw new NotSupportedException();
    public string LongName => throw new NotSupportedException();
    public required string ShortName { get; init; }

    public bool Overridden => true;
}
