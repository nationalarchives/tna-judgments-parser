#nullable enable

using System;
using System.IO;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

using Shouldly;

using UK.Gov.Legislation.Judgments.DOCX;

using Xunit;

namespace test.Docx;

public class TestThemes
{
    [Theory]
    [InlineData("minorHAnsi", "Arial")]
    [InlineData("minorAscii", "Arial")]
    [InlineData("majorHAnsi", "Aptos Display")]
    [InlineData("majorAscii", "Aptos Display")]
    [InlineData("minorEastAsia", "SimSun")]
    [InlineData("majorEastAsia", "SimHei")]
    [InlineData("minorBidi", "Tahoma")]
    [InlineData("majorBidi", "Times New Roman")]
    public void GetFontName_ThemeFontValue_ReturnsTypefaceFromTheme(string themeFont, string expected)
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.AddNewPart<ThemePart>().Theme = new Theme
        {
            ThemeElements = new ThemeElements
            {
                FontScheme = new FontScheme(
                    new MajorFont(
                        new LatinFont { Typeface = "Aptos Display" },
                        new EastAsianFont { Typeface = "SimHei" },
                        new SupplementalFont
                        {
                            Script = "Arab",
                            Typeface = "Times New Roman"
                        }),
                    new MinorFont(
                        new LatinFont { Typeface = "Arial" },
                        new EastAsianFont { Typeface = "SimSun" },
                        new SupplementalFont
                        {
                            Script = "Arab",
                            Typeface = "Tahoma"
                        }))
            }
        };

        var result = Themes.GetFontName(main, new ThemeFontValues(themeFont));

        result.ShouldBe(expected);
    }

    [Theory]
    [InlineData("minorHAnsi")]
    [InlineData("minorAscii")]
    [InlineData("majorHAnsi")]
    [InlineData("majorAscii")]
    [InlineData("minorEastAsia")]
    [InlineData("majorEastAsia")]
    [InlineData("minorBidi")]
    [InlineData("majorBidi")]
    public void GetFontName_NoTheme_ReturnsNull(string themeFont)
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();

        var result = Themes.GetFontName(main, new ThemeFontValues(themeFont));

        result.ShouldBeNull();
    }

    [Theory]
    [InlineData("minorHAnsi")]
    [InlineData("minorAscii")]
    [InlineData("majorHAnsi")]
    [InlineData("majorAscii")]
    [InlineData("minorEastAsia")]
    [InlineData("majorEastAsia")]
    [InlineData("minorBidi")]
    [InlineData("majorBidi")]
    public void GetFontName_ThemeWithoutFonts_ReturnsNull(string themeFont)
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.AddNewPart<ThemePart>().Theme = new Theme
        {
            ThemeElements = new ThemeElements { FontScheme = new FontScheme(new MajorFont(), new MinorFont()) }
        };

        var result = Themes.GetFontName(main, new ThemeFontValues(themeFont));

        result.ShouldBeNull();
    }

    [Fact]
    public void GetFontName_UnrecognisedThemeFont_ThrowsArgumentOutOfRangeException()
    {
        using var stream = new MemoryStream();
        using var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();

        var act = () => Themes.GetFontName(main, new ThemeFontValues("unknown"));

        act.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
