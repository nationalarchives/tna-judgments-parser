#nullable enable

namespace UK.Gov.Legislation.Judgments.Parse;

internal class WNamedDate : INamedDate
{
    public required string Date { get; init; }

    public required string Name { get; init; }
}
