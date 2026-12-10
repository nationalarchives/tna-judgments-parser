#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using static UK.Gov.Legislation.Lawmaker.XmlNamespaces;

namespace UK.Gov.Legislation.Lawmaker.Date;

public abstract partial record DocDate() : IBuildable<XNode>
{
    public abstract XNode? Build(Document document);


    // Only dates of the format "d MMMM yyyy" with or without an ordinal suffix will parse successfully
    // or just a year "yyyy"
    // e.g. "17th June 2025", "9 October 2021", "2025"
    // Any other format will result in the date attribute being set to "9999-01-01"
    private static readonly CultureInfo[] cultures = [CultureInfo.GetCultureInfo("en-GB"), CultureInfo.GetCultureInfo("cy-GB")];
    private static readonly Dictionary<string, string> formats = new() {
            { "d MMMM yyyy", "d'th' MMMM yyyy" },
            { "yyyy", "yyyy"},
    };


    public static DocDate ToDate(string? text, ReferenceKey key)
    {
        if (string.IsNullOrEmpty(text)) return new NoDate();
        // Strip the ordinal suffix for parsing only; the original text (with
        // its suffix) is preserved below as the displayed docDate text.
        var parseableText = text;
        Match match = OrdinalPostfix().Match(text);
        if (match.Success)
        {
            parseableText = text.Replace(match.Value, match.Groups[1].Value);
        }

        if (PlaceholderRegex().IsMatch(parseableText))
        {
            return new PlaceholderDate();
        }

        foreach (CultureInfo culture in cultures)
        {
            foreach (var format in formats.Keys)
            {
                if (DateTime.TryParseExact(
                    parseableText,
                    format,
                    culture,
                    DateTimeStyles.None,
                    out DateTime dateTime))
                {
                    return new ValidDate(dateTime, text, formats[format], key);
                }
            }
        }
        if (string.IsNullOrEmpty(text?.Trim()))
        {
            return new NoDate();
        }
        else
        {
            return new UnknownDate(text);
        }
    }

    // "***" is a placeholder for dates
    // We check for 2 or more for safety
    [GeneratedRegex(@"\*\*\**")]
    private static partial Regex PlaceholderRegex();

    [GeneratedRegex(@"(\d+)(st|nd|rd|th)")]
    private static partial Regex OrdinalPostfix();
};

record PlaceholderDate() : DocDate
{
    public override XNode? Build(Document _) =>
        new XElement(akn + "docDate",
            new XAttribute("date", "9999-01-01")
        );
};

record ValidDate(DateTime Date, string DateText, string Format, ReferenceKey Key) : DocDate
{
    public override XNode Build(Document document)
    {
        Reference _ = document.Metadata
            .Register(new Reference(Key, Date.ToString("o", System.Globalization.CultureInfo.InvariantCulture)));
        return new XElement(akn + "docDate",
            new XAttribute("date", Date.ToString("yyyy-MM-dd")),
            new XText(DateText));
    }

};

record NoDate() : DocDate
{
    public override XNode? Build(Document _) =>
        new XElement(akn + "docDate",
            new XAttribute("date", "9999-01-01")
        );
};

record UnknownDate(string Text) : DocDate
{
    public override XNode Build(Document _) =>
        new XElement(akn + "docDate",
            new XAttribute("date", "9999-01-01"),
            new XText(Text)
        );
}
