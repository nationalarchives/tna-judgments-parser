#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

using Shouldly;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;

using Xunit;

using W = DocumentFormat.OpenXml.Wordprocessing;

namespace UK.Gov.Legislation.Lawmaker;

/// <summary>
/// Unnumbered paragraphs that are not taken up during parsing are output as unknownImport
/// paragraphs rather than as level class="unnumberedParagraph" (LCO-5194).
/// </summary>
public class TestUnnumberedParagraphs
{

    [Fact]
    public void UnnumberedParagraph_AfterLeaf_IsAddedToItAsUnknownLine()
    {
        WLine first = CreateLine("The first paragraph.");
        WLine extra = CreateLine("A paragraph the parser could not recognise.");
        var leaf = new Prov2Leaf { TagName = Prov2Name.subsection, Contents = [first] };
        List<IDivision> divisions = [leaf, new UnnumberedLeaf { Contents = [extra] }];

        LegislationParser.ReplaceUnnumberedParagraphs(divisions);

        divisions.ShouldHaveSingleItem().ShouldBeSameAs(leaf);
        leaf.Contents.Count.ShouldBe(2);
        leaf.Contents[0].ShouldBeSameAs(first);
        leaf.Contents[1].ShouldBeOfType<WUnknownLine>().TextContent.ShouldBe(extra.TextContent);
    }

    [Fact]
    public void UnnumberedParagraph_AsFirstChild_IsAddedToTheIntroOfItsParent()
    {
        WLine intro = CreateLine("This is how to make an omelette—");
        WLine step = CreateLine("First select 3 eggs");
        var child = new Para1Leaf { Contents = [CreateLine("add salt.")] };
        var parent = new Prov2Branch { TagName = Prov2Name.subsection, Intro = [intro], Children = [new UnnumberedLeaf { Contents = [step] }, child] };

        LegislationParser.ReplaceUnnumberedParagraphs([parent]);

        parent.Children.ShouldHaveSingleItem().ShouldBeSameAs(child);
        parent.Intro.Count.ShouldBe(2);
        parent.Intro[1].ShouldBeOfType<WUnknownLine>().TextContent.ShouldBe(step.TextContent);
    }

    [Fact]
    public void UnnumberedParagraph_WithNothingBeforeIt_BecomesUnknownLevel()
    {
        WLine line = CreateLine("; or");
        var para1 = new Para1Leaf { Contents = [CreateLine("the child dies.")] };
        List<IDivision> contents = [new UnnumberedLeaf { Contents = [line] }, para1];

        LegislationParser.ReplaceUnnumberedParagraphs(contents);

        contents.Count.ShouldBe(2);
        var unknown = contents[0].ShouldBeOfType<UnknownLevel>();
        unknown.Contents.ShouldHaveSingleItem().ShouldBeOfType<WUnknownLine>().TextContent.ShouldBe("; or");
        contents[1].ShouldBeSameAs(para1);
    }

    [Fact]
    public void UnnumberedBranch_HasItsChildrenPromotedToSiblings()
    {
        WLine intro = CreateLine("“maintained school” means—");
        var a = new Para1Leaf { Contents = [CreateLine("a community school;")] };
        var b = new Para1Leaf { Contents = [CreateLine("a pupil referral unit;")] };
        var previous = new Para1Leaf { Contents = [CreateLine("“maintained nursery school” means a nursery school;")] };
        List<IDivision> divisions = [previous, new UnnumberedBranch { Intro = [intro], Children = [a, b] }];

        LegislationParser.ReplaceUnnumberedParagraphs(divisions);

        divisions.ShouldBe([previous, a, b]);
        previous.Contents.Last().ShouldBeOfType<WUnknownLine>().TextContent.ShouldBe(intro.TextContent);
    }

    [Fact]
    public void UnnumberedParagraph_InsideQuotedStructure_IsReplaced()
    {
        var quotedStructure = new BlockQuotedStructure { Contents = [new UnnumberedLeaf { Contents = [CreateLine("; or")] }] };
        var leaf = new Prov2Leaf { TagName = Prov2Name.subsection, Contents = [new Mod { Contents = [CreateLine("at the end add—"), quotedStructure] }] };

        LegislationParser.ReplaceUnnumberedParagraphs([leaf]);

        quotedStructure.Contents.ShouldHaveSingleItem().ShouldBeOfType<UnknownLevel>();
    }

    private static WLine CreateLine(string text)
    {
        using var stream = new MemoryStream();
        using var doc = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        MainDocumentPart main = doc.AddMainDocumentPart();
        main.Document = new W.Document(new Body());
        return new WLine(main, new Paragraph(new Run(new Text(text))));
    }

}
