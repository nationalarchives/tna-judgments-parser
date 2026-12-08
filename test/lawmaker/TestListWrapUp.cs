#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

using Shouldly;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

using Xunit;

using W = DocumentFormat.OpenXml.Wordprocessing;

namespace UK.Gov.Legislation.Lawmaker;

/// <summary>
/// An unnumbered paragraph immediately after a nested list is parsed as the closing
/// words of that list, rather than as an unnumbered item in it (LCO-5193).
/// </summary>
public class TestListWrapUp
{

    private static readonly LanguageService Languages = new(["en"]);

    [Fact]
    public void UnnumberedParagraph_AfterNestedList_BecomesWrapUpOfThatList()
    {
        List<IBlock> lines = [
            Line("This Order makes provision about—", 0, 0),
            Line("(a)\tthe first matter, which includes—", 1440, 720),
            Line("(i)\tthe first sub-matter, and", 2160, 720),
            Line("(ii)\tthe second sub-matter,", 2160, 720),
            Line("in each case where the conditions are met;", 1440, 0),
            Line("(b)\tthe second matter.", 1440, 720),
        ];

        BlockList blockList = Parse(lines).ShouldHaveSingleItem().ShouldBeOfType<BlockList>();

        var items = blockList.Children.ShouldNotBeNull().Cast<BlockListItem>().ToList();
        items.Select(item => item.Number?.Text).ShouldBe(["(a)", "(b)"]);
        items[0].Children.Select(child => child.Number?.Text).ShouldBe(["(i)", "(ii)"]);
        items[0].WrapUp.ShouldNotBeNull().TextContent.ShouldBe("in each case where the conditions are met;");
        items[1].WrapUp.ShouldBeNull();
    }

    [Fact]
    public void UnnumberedParagraph_AfterDeeplyNestedList_BecomesWrapUpOfTheInnermostList()
    {
        List<IBlock> lines = [
            Line("(a)\tthe first matter, which includes—", 720, 720),
            Line("(i)\ta sub-matter, which includes—", 1440, 720),
            Line("(aa)\tthe first detail, and", 2160, 720),
            Line("(bb)\tthe second detail,", 2160, 720),
            Line("where relevant;", 1440, 0),
            Line("(ii)\tanother sub-matter.", 1440, 720),
        ];

        BlockListItem item = Parse(lines).ShouldHaveSingleItem().ShouldBeOfType<BlockList>()
            .Children.ShouldNotBeNull().ShouldHaveSingleItem().ShouldBeOfType<BlockListItem>();

        item.WrapUp.ShouldBeNull();
        var subItems = item.Children.ToList();
        subItems.Select(child => child.Number?.Text).ShouldBe(["(i)", "(ii)"]);
        subItems[0].Children.Select(child => child.Number?.Text).ShouldBe(["(aa)", "(bb)"]);
        subItems[0].WrapUp.ShouldNotBeNull().TextContent.ShouldBe("where relevant;");
    }

    [Fact]
    public void UnnumberedParagraph_AfterTopLevelList_IsLeftAsTextParagraph()
    {
        List<IBlock> lines = [
            Line("This Order makes provision about—", 0, 0),
            Line("(a)\tthe first matter, and", 1440, 720),
            Line("(b)\tthe second matter.", 1440, 720),
            Line("A paragraph after the list.", 0, 0),
        ];

        List<IBlock> result = Parse(lines);

        result.Count.ShouldBe(2);
        var items = result[0].ShouldBeOfType<BlockList>().Children.ShouldNotBeNull().Cast<BlockListItem>().ToList();
        items.ShouldAllBe(item => item.WrapUp == null);
        result[1].ShouldBeOfType<WLine>().TextContent.ShouldBe("A paragraph after the list.");
    }

    [Fact]
    public void UnnumberedParagraph_IntroducingDeeperList_IsNotWrapUp()
    {
        List<IBlock> lines = [
            Line("(a)\tthe first matter, which includes—", 720, 720),
            Line("(i)\tthe first sub-matter,", 1440, 720),
            Line("and any of the following—", 720, 0),
            Line("(aa)\tthe first detail.", 2160, 720),
        ];

        BlockListItem item = Parse(lines).ShouldHaveSingleItem().ShouldBeOfType<BlockList>()
            .Children.ShouldNotBeNull().ShouldHaveSingleItem().ShouldBeOfType<BlockListItem>();

        item.WrapUp.ShouldBeNull();
        var subItems = item.Children.ToList();
        subItems.Count.ShouldBe(2);
        subItems[1].Number.ShouldBeNull();
        subItems[1].Children.ShouldHaveSingleItem().Number.ShouldNotBeNull().Text.ShouldBe("(aa)");
    }

    [Fact]
    public void Builder_WritesWrapUpAsListWrapUpAfterTheNestedItems()
    {
        List<IBlock> lines = [
            Line("(a)\tthe first matter, which includes—", 720, 720),
            Line("(i)\tthe first sub-matter, and", 1440, 720),
            Line("(ii)\tthe second sub-matter,", 1440, 720),
            Line("in each case where the conditions are met;", 720, 0),
        ];

        XmlElement root = Build(Parse(lines));

        XmlNode nested = root.SelectSingleNode("//*[local-name()='item']/*[local-name()='blockList']").ShouldNotBeNull();
        nested.ChildNodes.Cast<XmlNode>().Select(node => node.LocalName)
            .ShouldBe(["listIntroduction", "item", "item", "listWrapUp"]);
        nested.LastChild.ShouldNotBeNull().InnerText.ShouldBe("in each case where the conditions are met;");
    }

    private static List<IBlock> Parse(List<IBlock> lines) =>
        BlockList.ParseFrom(new BlockParser(lines) { LanguageService = Languages }).ToList();

    private static XmlElement Build(IEnumerable<IBlock> blocks)
    {
        var builder = new Builder(null!, Languages);
        var doc = (XmlDocument)typeof(Judgments.AkomaNtoso.Builder)
            .GetField("doc", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(builder)!;
        XmlElement root = doc.CreateElement("root", Judgments.AkomaNtoso.Builder.ns);
        doc.AppendChild(root);
        typeof(Builder).GetMethod("AddBlocks", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(builder, [root, blocks]);
        return root;
    }

    private static readonly MainDocumentPart Main = CreateMain();

    private static MainDocumentPart CreateMain()
    {
        var stream = new MemoryStream();
        var doc = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        MainDocumentPart main = doc.AddMainDocumentPart();
        main.Document = new W.Document(new Body());
        return main;
    }

    private static WLine Line(string text, int left, int hanging)
    {
        var indentation = new Indentation { Left = left.ToString() };
        if (hanging != 0)
            indentation.Hanging = hanging.ToString();
        var run = new Run();
        var parts = text.Split('\t');
        for (var i = 0; i < parts.Length; i++)
        {
            if (i > 0)
                run.AppendChild(new TabChar());
            run.AppendChild(new Text(parts[i]) { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve });
        }
        return new WLine(Main, new Paragraph(new ParagraphProperties(indentation), run));
    }

}
