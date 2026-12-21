#nullable enable

namespace UK.Gov.Legislation.Judgments;

internal interface INamedDate
{
    string Date { get; }

    string Name { get; }
}
