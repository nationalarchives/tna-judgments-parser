#nullable enable

using System.Linq;

using DocumentFormat.OpenXml.Wordprocessing;

using UK.Gov.Legislation.Judgments.Parse;

namespace test.parsers;

public abstract class ParserTestBase
{
    private protected static readonly WLine LineTemplate = new(null, new Paragraph());
    private static readonly RunProperties EmptyStyling = EnsureInADocument(new RunProperties());
    protected static readonly RunProperties BoldStyling = EnsureInADocument(new RunProperties(new Bold()));
    protected static readonly RunProperties ItalicStyling = EnsureInADocument(new RunProperties(new Italic()));
    protected static readonly RunProperties UnderlineStyling = EnsureInADocument(new RunProperties(new Underline()));

    /// <summary>
    /// Places the run properties inside a document, because <see cref="WText.GetCSSStyles"/> looks up the
    /// document that its run properties belong to and throws if they don't belong to one.
    /// </summary>
    private static RunProperties EnsureInADocument(RunProperties properties)
    {
        if (properties.Parent is null)
        {
            _ = new Document(new Body(new Paragraph(new Run(properties))));
        }

        return properties;
    }

    private protected static WLine TextLine(params string[] text)
    {
        return new WLine(LineTemplate, text.Select(t => new WText(t, null)));
    }

    private protected static WRow RowOf(params string[] cells)
    {
        return new WRow(TableOf(), null, null, cells.Select(c => CellOf(c)));
    }

    private protected static WRow RowOf(WCell[] cells)
    {
        return new WRow(TableOf(), null, null, cells);
    }

    private protected static WCell CellOf(params string[] lines)
    {
        return new WCell(RowOf(), null, lines.Select(l => TextLine(l)));
    }

    private protected static WCell CellWithOneLineOf(params string[] text)
    {
        return new WCell(RowOf(), null, [TextLine(text)]);
    }

    private protected static WTable TableOf(params string[][] rows)
    {
        return new WTable(null, null, null, rows.Select(RowOf));
    }

    private protected static WTable TableOf(WRow[] rows)
    {
        return new WTable(null, null, null, rows);
    }

    private protected static WTab Tab()
    {
        return new WTab(new TabChar());
    }

    private protected static WText Text(string s)
    {
        return StyledText(s, EmptyStyling);
    }

    private protected static WText ColouredText(string text, string colour)
    {
        return StyledText(text, new RunProperties(new Color { Val = colour }));
    }

    private protected static WLine ColouredLine(string text, string colour)
    {
        return StyledLine(text, new RunProperties(new Color { Val = colour }));
    }

    private static WText StyledText(string text, RunProperties properties)
    {
        return new WText(text, EnsureInADocument(properties));
    }

    private protected static WLine StyledLine(string text, RunProperties properties)
    {
        return new WLine(LineTemplate, [StyledText(text, properties)]);
    }
}
