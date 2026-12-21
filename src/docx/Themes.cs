#nullable enable

using System;
using System.Linq;

using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace UK.Gov.Legislation.Judgments.DOCX;

internal static class Themes
{
    internal static string? GetFontName(MainDocumentPart main, ThemeFontValues theme)
    {
        var fontScheme = main.ThemePart?.Theme?.ThemeElements?.FontScheme;

        if (theme == ThemeFontValues.MinorAscii || theme == ThemeFontValues.MinorHighAnsi)
            return LatinTypeface(fontScheme?.MinorFont);
        if (theme == ThemeFontValues.MajorAscii || theme == ThemeFontValues.MajorHighAnsi)
            return LatinTypeface(fontScheme?.MajorFont);

        if (theme == ThemeFontValues.MinorEastAsia)
            return EastAsianTypeface(fontScheme?.MinorFont);
        if (theme == ThemeFontValues.MajorEastAsia)
            return EastAsianTypeface(fontScheme?.MajorFont);

        if (theme == ThemeFontValues.MinorBidi)
            return ArabicTypeface(fontScheme?.MinorFont);
        if (theme == ThemeFontValues.MajorBidi)
            return ArabicTypeface(fontScheme?.MajorFont);

        throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unrecognised theme font");
    }

    private static string? LatinTypeface(FontCollectionType? fonts) => fonts?.LatinFont?.Typeface?.Value;

    private static string? EastAsianTypeface(FontCollectionType? fonts) => fonts?.EastAsianFont?.Typeface?.Value;

    private static string? ArabicTypeface(FontCollectionType? fonts) =>
        fonts?.Elements<SupplementalFont>().FirstOrDefault(font => font.Script == "Arab")?.Typeface?.Value;
}
