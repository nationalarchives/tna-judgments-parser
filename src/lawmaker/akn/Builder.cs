
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using DocumentFormat.OpenXml.Wordprocessing;

using Microsoft.Extensions.Logging;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.DOCX;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.Legislation.Lawmaker.Headers;

using AkN = UK.Gov.Legislation.Judgments.AkomaNtoso;
using CSS = UK.Gov.Legislation.Judgments.DOCX.CSS;

namespace UK.Gov.Legislation.Lawmaker;


partial class Builder(Document bill, LanguageService languageService) : AkN.Builder
{

    protected override string UKNS => "https://www.legislation.gov.uk/namespaces/UK-AKN";

    public static XmlDocument Build(Document bill, LanguageService languageService)
    {
        return new Builder(bill, languageService).Build();
    }

    private readonly Document bill = bill;

    /// <summary>
    /// Whole-paragraph emphasis (bold/italic/underline) for the <c>WLine</c> currently
    /// being built as text/lists content, to be layered onto every run of that line even
    /// when the run itself carries no formatting of its own. Only set while building
    /// non-standard schedule/blockList content, where a whole-bold line cannot instead be
    /// preserved by converting it to a <c>&lt;heading&gt;</c> (see LCO-5116).
    /// </summary>
    private Dictionary<string, string> paragraphEmphasis;

    /// <summary>
    /// Tracks recursion depth through <see cref="AddInline"/>, so <see cref="paragraphEmphasis"/>
    /// only applies to a formatted-text run that is a direct child of the block/intro that set it -
    /// never to text nested inside a named inline container (e.g. <c>&lt;shortTitle&gt;</c>,
    /// <c>&lt;def&gt;</c>), which already carries its own semantic meaning and must not be
    /// blanket-emphasised just because the containing paragraph happens to be.
    /// </summary>
    private int inlineDepth = 0;

    protected override Dictionary<string, string> GetInlineFormatting(IFormattedText model)
    {
        Dictionary<string, string> styles = base.GetInlineFormatting(model);
        if (paragraphEmphasis is not null && inlineDepth <= 1)
            foreach (KeyValuePair<string, string> entry in paragraphEmphasis)
                if (!styles.ContainsKey(entry.Key))
                    styles[entry.Key] = entry.Value;
        return styles;
    }

    private static Dictionary<string, string> WholeParagraphEmphasis(WLine line)
    {
        Dictionary<string, string> emphasis = [];
        if (line is null)
            return emphasis;
        if (line.IsAllBold())
            emphasis["font-weight"] = "bold";
        if (line.IsAllItalicized())
            emphasis["font-style"] = "italic";
        if (line.IsAllUnderlined())
            emphasis["text-decoration-line"] = "underline";
        return emphasis;
    }

    private XmlDocument Build()
    {
        XmlElement akomaNtoso = CreateAndAppend("akomaNtoso", doc);
        akomaNtoso.SetAttribute("xmlns:ukl", UKNS);


        XmlElement main = CreateAndAppend("bill", akomaNtoso);
        main.SetAttribute("name", bill.Type.ToString().ToLower());
        AddHeader(main, bill.Header);
        AddBody(main, bill.Body, bill.Schedules); // bill.Schedules will always be empty here as they are part of bill.Body
        AddConclusions(main, bill.Conclusions);

        Metadata.ExtractTitle(bill, logger, bill.Metadata);
        main.PrependChild(bill.Metadata.Build(bill).ToXmlNode(main.OwnerDocument));

        return doc;
    }

    private void AddHeader(XmlElement main, IHeader header)
    {
        if (header is NIHeader niHeader)
        {
            if (niHeader?.CoverPage?.Blocks?.ToList() is not null)
            {
                AddCoverPage(main, niHeader?.CoverPage?.Blocks?.ToList());
            }
            if (niHeader?.Preface?.Blocks?.ToList() is not null)
            {
                AddPreface(main, niHeader?.Preface?.Blocks?.ToList());
            }
            if (niHeader?.Preamble?.Blocks?.ToList() is not null)
            {
                AddPreamble(main, niHeader?.Preamble?.Blocks?.ToList());
            }
        }
        else if (header is SPHeader spHeader)
        {
            // ignore building the cover page for now
            if (spHeader.Preface is IBuildable<XNode> preface)
            {
                main.AppendChild(preface.Build(bill).ToXmlNode(main.OwnerDocument));
            }

        }
        else if (header is UKHeader ukHeader)
        {
            if (ukHeader.Preface is IBuildable<XNode> preface)
            {
                main.AppendChild(preface.Build(bill).ToXmlNode(main.OwnerDocument));
            }
            if (ukHeader.Preamble is IBuildable<XNode> preamble)
            {
                main.AppendChild(preamble.Build(bill).ToXmlNode(main.OwnerDocument));
            }
            // ensure our metadata is registered
            if (ukHeader.Title is not null)
            {
                bill.Metadata.Register(new Reference(ReferenceKey.varBillTitle, ukHeader.Title.NormalizedContent));
            }
            if (ukHeader.StageVersion is not null)
            {
                bill.Metadata.Register(new Reference(ReferenceKey.varStageVersion, ukHeader.StageVersion.Stage.ShowAs));
            }

        }
        else if (header is CMHeader cmHeader)
        {
            if (cmHeader.Preface is IBuildable<XNode> preface)
            {
                main.AppendChild(preface.Build(bill).ToXmlNode(main.OwnerDocument));
            }
            if (cmHeader.Title is not null)
            {
                bill.Metadata.Register(new Reference(ReferenceKey.varBillTitle, cmHeader.Title.NormalizedContent));
            }
        }

    }

    private void AddCoverPage(XmlElement bill, IList<IBlock> coverPage)
    {
        XmlElement e = CreateAndAppend("coverPage", bill);
        AddBlocks(e, coverPage);
    }

    private void AddPreface(XmlElement bill, IList<IBlock> prefaceElements)
    {
        if (prefaceElements.Count <= 0)
        {
            logger.LogWarning("The parsed Preface elements were empty!");
            return;
        }
        if (prefaceElements.All(e => e is IBuildable<XNode>))
        {
            foreach (XmlNode node in prefaceElements
                .OfType<IBuildable<XNode>>()
                .Select(e => e.Build(this.bill).ToXmlNode(bill.OwnerDocument)))
            {
                bill.AppendChild(node);
            }
            return;
        }
        XmlElement preface = CreateAndAppend("preface", bill);
        preface.SetAttribute("eId", "preface");
        XmlElement longTitle = CreateAndAppend("longTitle", preface);

        List<string> standardPrefaceElements = ["A", "Bill", "To"];
        // We could make this a bit more robust by also allowing "A Bill to" text that isn't in separate IBlocks
        IEnumerable<XmlElement> elements = prefaceElements
            .Select(block =>
            {
                if (block is not WLine)
                {
                    logger.LogWarning("Preface contains an element that isn't a WLine!");
                    return null;
                }
                var line = block as WLine;
                XmlElement p = doc.CreateElement("p", ns);
                var text = Regex.Replace(line.NormalizedContent, @"\s", "").ToLower();
                switch (text)
                {
                    case "a":
                        p.SetAttribute("class", ns, "A");
                        p.InnerText = "A";
                        break;
                    case "bill":
                        p.SetAttribute("class", ns, "Bill");
                        p.InnerText = "bill";
                        break;
                    case "to":
                        p.SetAttribute("class", ns, "To");
                        p.InnerText = "to";
                        break;
                    default:
                        p.InnerText = line.NormalizedContent;
                        break;
                }
                return p;
            })
            .Where(b => b is not null);
        IEnumerable<XmlElement> longTitleText =
        elements
        .TakeWhile(e => standardPrefaceElements.Contains(e.GetAttribute("class", ns)))
        .Append(
            elements
            .SkipWhile(e => standardPrefaceElements.Contains(e.GetAttribute("class", ns)))
            .Aggregate((XmlElement acc, XmlElement element) =>
            {
                acc.InnerText = acc.InnerText + " " + element.InnerText;
                return acc;
            }));
        // LNI-224: For now we can assume any text content in the preface is the longTitle and
        // should just be in one <p> tag
        foreach (XmlElement element in longTitleText)
        {
            longTitle.AppendChild(element);
        }
    }

    private void AddPreamble(XmlElement bill, IList<IBlock> preamble)
    {
        if (preamble.Count <= 0)
        {
            return;
        }
        XmlElement e = CreateAndAppend("preamble", bill);
        e.SetAttribute("eId", "preamble");
        XmlElement formula = CreateAndAppend("formula", e);
        formula.SetAttribute("name", "enactingText");

        if (this.bill.Type.IsSecondaryDocName())
        {
            AddBlocks(formula, preamble);
            return;
        }

        foreach (IBlock block in preamble)
        {
            XmlElement element = doc.CreateElement("p", ns);
            if (!(block is WLine line))
                continue;
            element.InnerText = line.NormalizedContent;
            element = TransformPreambleText(element);
            formula.AppendChild(element);
        }
    }

    private XmlElement TransformPreambleText(XmlElement pElement)
    {
        const string ENACTING_PREFIX = "be it enacted";
        var preambleText = pElement.InnerText;
        if (!preambleText.ToLower().StartsWith(ENACTING_PREFIX))
        {
            logger.LogWarning("Enacting text is malformed and does not start with \'BE IT ENACTED\'");
            return pElement;
        }
        var enactingPrefix = preambleText[..ENACTING_PREFIX.Length];

        XmlElement dropCapB = doc.CreateElement("inline", ns);
        dropCapB.SetAttribute("name", "dropCap");
        dropCapB.InnerText = enactingPrefix[..1];
        XmlElement smallCaps = doc.CreateElement("inline", ns);
        smallCaps.SetAttribute("name", "smallCaps");
        smallCaps.InnerText = enactingPrefix[1..ENACTING_PREFIX.Length].ToLower();
        XmlText text = doc.CreateTextNode(preambleText[ENACTING_PREFIX.Length..]);

        pElement.RemoveAll();
        pElement.AppendChild(dropCapB);
        pElement.AppendChild(smallCaps);
        pElement.AppendChild(text);
        return pElement;
    }

    private void AddConclusions(XmlElement main, IList<BlockContainer> conclusionElements)
    {
        if (conclusionElements.Count <= 0)
        {
            logger.LogWarning("The parsed Conclusions elements were empty!");
            return;
        }
        XmlElement conc = CreateAndAppend("conclusions", main);
        conc.SetAttribute("eId", "backCover");
        foreach (BlockContainer blockContainer in conclusionElements)
        {
            AddBlockContainer(conc, blockContainer);
        }
    }

    private void AddBody(XmlElement main, IList<IDivision> divisions, IList<Schedule> schedules)
    {
        XmlElement body = CreateAndAppend("body", main);
        foreach (IDivision division in divisions)
        {
            AddDivision(body, division);
        }
    }

    /* */

    private void AddBlocks(XmlElement parent, IEnumerable<IBlock> blocks)
    {
        if (blocks is null)
        {
            return;
        }
        foreach (IBlock block in blocks)
        {
            if (block is IBuildable<XNode> buildable)
            {
                parent.AppendChild(buildable.Build(bill).ToXmlNode(parent.OwnerDocument));
                continue;
            }
            if (block is WOldNumberedParagraph np)
            {
                // In Lawmaker, by default, all numbered paragraphs should be marked up
                // as regular p elements
                List<IInline> inlines = [np.Number];
                if (np.Contents.Count() > 0)
                    inlines.AddRange([new WText(" ", null), .. np.Contents]);
                p(parent, new WLine(np, inlines));
            }
              else if (block is FormulaBlock formulaBlock)
            {
                AddFormulaBlock(parent, formulaBlock);
            }
            else if (block is ILine line)
            {
                p(parent, line);
            }
            else if (block is Mod mod)
            {
                AddMod(parent, mod);
            }
            else if (block is ITable table)
            {
                AddTable(parent, table);
            }
            else if (block is LdappTableBlock tableBlock)
            {
                AddTableBlock(parent, tableBlock);
            }
            else if (block is IQuotedStructure qs)
            {
                AddQuotedStructure(parent, qs);
            }
            else if (block is IDivWrapper wrapper)
            {
                AddDivision(parent, wrapper.Division);
            }
            else if (block is BlockList blockList)
            {
                AddBlockList(parent, blockList);
            }
            else if (block is BlockListItem item)
            {
                AddBlockListItem(parent, item);
            }
            else if (block is ISignatureBlock sigBlock)
            {
                AddSigBlock(parent, sigBlock);
            }
            else if (block is BlockContainer blockContainer)
            {
                AddBlockContainer(parent, blockContainer);
            }
            else
            {
                throw new Exception(block.GetType().ToString());
            }
        }
    }

    protected override XmlElement AddAndWrapText(XmlElement parent, string name, IFormattedText model)

    {
        // remove leading and trailing whitespace from name.
        return base.AddAndWrapText(parent, name.Trim(), model);
    }

    protected override void p(XmlElement parent, ILine line)
    {
        if (line is IUnknownLine)
        {
            // Putting this here for now, this should eventually be moved to a method IUnknownLine.Add(parent)
            // but for now we need access to the AddInline method
            // LCO-5194: trim and apply the paragraph style's emphasis, the same as an ordinary <p>
            ILine stripped = TrimLine(line);
            XmlElement p = parent.OwnerDocument.CreateElement("p", parent.NamespaceURI);
            p.SetAttribute("class", parent.NamespaceURI, "unknownImport");
            ContainingParagraphStyle = stripped.Style;
            paragraphEmphasis = WholeParagraphEmphasis(stripped as WLine ?? line as WLine);
            foreach (IInline inline in stripped.Contents)
            {
                AddInline(p, inline);
            }
            ContainingParagraphStyle = null;
            paragraphEmphasis = null;
            parent.AppendChild(p);
        }
        else
            base.p(parent, TrimLine(line));
    }

    /// <summary>
    /// A wrapper for the <c>Block</c> method which strips leading and trailing white space from <paramref name="line"/>,
    /// before inserting it as an XML element with tagname <paramref name="name"/> as a child of <paramref name="parent"/>.
    /// </summary>
    /// <param name="parent">The parent element</param>
    /// <param name="line">The line to be added as a child element</param>
    /// <param name="name">The tag name of the inserted child element</param>
    /// <returns>The resulting child XML element</returns>
    protected override XmlElement Block(XmlElement parent, ILine line, string name)
    {
        ILine stripped = TrimLine(line);
        XmlElement block = doc.CreateElement(name, ns);
        parent.AppendChild(block);
        if (stripped.Style is not null)
            block.SetAttribute("class", stripped.Style);
        Dictionary<string, string> styles = stripped.GetCSSStyles();
        if (styles.Count > 0)
            block.SetAttribute("style", CSS.SerializeInline(styles));
        ContainingParagraphStyle = stripped.Style;
        // Only plain <p> content (not <heading>/<subheading>/<shortTitle>/etc., which
        // already convey their own semantic emphasis) should get whole-paragraph
        // style-driven formatting filled in - see LCO-5116.
        if (name == "p")
            paragraphEmphasis = WholeParagraphEmphasis(stripped as WLine ?? line as WLine);
        XmlElement tblock = doc.CreateElement("tblock", ns);
        var imgAdded = false;
        foreach (IInline inline in stripped.Contents)
            // If line contains image, wrap with tblock first
            if (inline is WImageRef wimageRef && !imgAdded)
            {
                parent.AppendChild(tblock);
                tblock.SetAttribute("class", ns, "image centre");
                tblock.AppendChild(block);
                AddInline(block, inline);
                imgAdded = true;
            }
            else
            {
                AddInline(block, inline);
            }
        ContainingParagraphStyle = null;
        paragraphEmphasis = null;
        return block;
    }

    /// <summary>
    /// Trims any whitespace from the beginning or end of a line.
    /// </summary>
    /// <param name="line">The line to trim</param>
    /// <returns>The trimmed line</returns>
    private ILine TrimLine(ILine line)
    {
        if (line is not WLine wLine)
            return line;

        List<IInline> trimmedInlines = [];

        // Remove starting and ending inlines which are entirely white space
        IEnumerable<IInline> newContents = line.Contents
            .SkipWhile(IInline.IsEmpty).Reverse()
            .SkipWhile(IInline.IsEmpty).Reverse();

        // Return early if newContents is empty which means line only contains whitespaces
        if (!newContents.Any())
            return line;

        // Trim start of first inline
        IInline first = newContents.First();
        if (first is WText text)
        {
            // regex selects any leading whitespace and removes it
            var fixedText = Regex.Replace(text.Text, @"^\s*", "");
            if (newContents.Count() == 1)
            {
                // if there is only one WLine also removes trailing whitespace
                fixedText = Regex.Replace(fixedText, @"\s*$", "");
            }
            var fixedInline = new WText(fixedText, text.properties);
            trimmedInlines.Add(fixedInline);
        }
        else
            trimmedInlines.Add(first);

        // Add middle inlines
        if (newContents.Count() >= 3)
            trimmedInlines.AddRange(newContents.Skip(1).SkipLast(1));

        // Trim end of last inline
        if (newContents.Count() >= 2)
        {
            IInline last = newContents.Last();
            if (last is WText text2)
            {
                // regex selects any trailing whitespace and removes it
                var fixedText = Regex.Replace(text2.Text, @"\s*$", "");
                var fixedInline = new WText(fixedText, text2.properties);
                trimmedInlines.Add(fixedInline);
            }
            else
                trimmedInlines.Add(last);
        }
        return new WLine(line as WLine, trimmedInlines);
    }

    private int quoteDepth = 0;

    protected override void AddQuotedStructure(XmlElement parent, IQuotedStructure qs)
    {
        XmlElement e = CreateAndAppend("quotedStructure", parent);
        if (qs is BlockQuotedStructure qs2)
        {
            if (qs2.StartQuote is not null)
                e.SetAttribute("startQuote", qs2.StartQuote);
            if (qs2.EndQuote is not null)
                e.SetAttribute("endQuote", qs2.EndQuote);
            if (qs2.AppendText is not null)
                AddAppendText(parent, qs2.AppendText);
            e.SetAttribute("indent", UKNS, "indent0");

            // These contexts modify parsing behaviour, but should NOT be reflected in the context attribute
            if (new[] { Context.REGULATIONS, Context.RULES, Context.ARTICLES }.Contains(qs2.Context))
                qs2.Context = Context.SECTIONS;
            e.SetAttribute("context", UKNS, Contexts.ToBodyOrSch(qs2.Context));
            e.SetAttribute("docName", UKNS, qs2.DocName.ToString().ToLower());

            if (qs2.HasInvalidCode)
                e.SetAttribute("class", UKNS, "unknownImport");
        }
        quoteDepth += 1;
        AddDivisions(e, qs.Contents);
        quoteDepth -= 1;
    }

    protected override void AddFootnote(XmlElement parent, IFootnote fn)
    {
        XmlElement authorialNote = doc.CreateElement("authorialNote", ns);
        parent.AppendChild(authorialNote);
        authorialNote.SetAttribute("class", ns, "footnote");
        authorialNote.SetAttribute("marker", fn.Marker);
        IEnumerable<IBlock> content = FootnoteEnricher.EnrichInside(fn.Content);
        blocks(authorialNote, content);
    }

    // An approximate conversation based on how the Lawmaker editor converts image size into mm
    // The numbers are not perfect and resulted from trial and error
    private double PtToMM(double pt)
    {
        return Math.Floor(pt * 25.4 / 300 * 1.44); //transforming between different measurements
    }

    // Extract float CSS values as set them on `img`
    private void ExtractDimensions(XmlElement img, IImageRef model)
    {
        foreach (var style in model.Style.Split(";", StringSplitOptions.TrimEntries))
        {
            if (style.Split(":", 2, StringSplitOptions.TrimEntries) is [var key, var val]
                && double.TryParse(Regex.Replace(val, @"[^0-9.-]", ""), out var parsedValue))
            {
                img.SetAttribute(key, PtToMM(parsedValue).ToString());
            }
        }
    }

    protected override void AddImageRef(XmlElement parent, IImageRef model)
    {
        XmlElement img = doc.CreateElement("img", ns);
        img.SetAttribute("src", "/document/image?filename=" + model.Src + "&ds=LEGI_DRAFTING");
        img.SetAttribute("alt", model.Src);
        if (model.Style is not null)
        {
            img.SetAttribute("style", model.Style);
            ExtractDimensions(img, model);
        }
        parent.AppendChild(img);
    }

    private void AddFormulaBlock(XmlElement parent, FormulaBlock formulaBlock)
    {
        XmlElement tblock = CreateAndAppend("tblock", parent);
        tblock.SetAttribute("class", AknNamespace, "formula");
        XmlElement foreign = CreateAndAppend("foreign", tblock);
        foreign.AppendChild(doc.ImportNode(formulaBlock.Math.MathML, true));
    }

    protected void AddBlockList(XmlElement parent, BlockList blockList)
    {
        XmlElement bl = CreateAndAppend("blockList", parent);
        if (blockList.Intro is not null)
        {
            XmlElement intro = CreateAndAppend("listIntroduction", bl);
            ContainingParagraphStyle = blockList.Intro.Style;
            paragraphEmphasis = WholeParagraphEmphasis(blockList.Intro);
            AddInlines(intro, blockList.Intro.Contents);
            ContainingParagraphStyle = null;
            paragraphEmphasis = null;
        }
        AddBlocks(bl, blockList.Children);
    }

    protected void AddBlockListItem(XmlElement parent, BlockListItem item)
    {
        XmlElement itemElement = CreateAndAppend("item", parent);
        if (item.Number is not null)
        {
            // Handle Word's weird bullet character.
            var newNum = new string(item.Number.Text.Select(c => ((uint)c == 61623) ? '\u2022' : c).ToArray());
            if (item.Number is WText wText)
                AddAndWrapText(itemElement, "num", new WText(newNum, wText.properties));
            else if (item.Number is WNumText WNumText)
                AddAndWrapText(itemElement, "num", new WNumText(WNumText, newNum));
            else
                AddAndWrapText(itemElement, "num", new WText(newNum, null));
        }
        if (item.Children.Count() > 0)
        {
            /* Handle nested BlockListItem children.
             * In which case we must wrap them in a BlockList element:
             *
             * <item>                           <item>
             *     <num>(1)</num>                   <num>(1)</num>
             *     <p>Text1</p>                     <blockList>
             *     <item>                               <listIntroduction>Text1</listIntroduction>
             *         <num>(a)</num>      --->         <item>
             *         <p>Text2</p>                         <num>(a)</num>
             *     </item>                                  <p>Text2</p>
             *     ...                                  </item>
             * </item>                                  ...
             *                                      </blockList>
             *                                  </item>
             */
            XmlElement blockListElement = CreateAndAppend("blockList", itemElement);
            // Handle listIntroduction
            XmlElement listIntroductionElement = CreateAndAppend("listIntroduction", blockListElement);
            foreach (IBlock block in item.Intro)
            {
                if (block is WLine line)
                {
                    ContainingParagraphStyle = line.Style;
                    paragraphEmphasis = WholeParagraphEmphasis(line);
                    AddInlines(listIntroductionElement, line.Contents);
                    ContainingParagraphStyle = null;
                    paragraphEmphasis = null;
                }
                else
                    AddBlocks(listIntroductionElement, [block]);
            }
            // Handle nested blockList children
            AddBlocks(blockListElement, item.Children);
            if (item.WrapUp is not null)
            {
                XmlElement listWrapUpElement = CreateAndAppend("listWrapUp", blockListElement);
                ContainingParagraphStyle = item.WrapUp.Style;
                paragraphEmphasis = WholeParagraphEmphasis(item.WrapUp);
                AddInlines(listWrapUpElement, item.WrapUp.Contents);
                ContainingParagraphStyle = null;
                paragraphEmphasis = null;
            }
        }
        else
            AddBlocks(itemElement, item.Intro);
    }

    protected void AddSigBlock(XmlElement parent, ISignatureBlock sig)
    {
        XmlElement block = CreateAndAppend("block", parent);
        block.SetAttribute("name", sig.Name);

        string dateString = null;
        if (sig.Name.Equals("date"))
        {
            // Only dates of the format "d MMMM yyyy" with or without an ordinal suffix will parse successfully
            // e.g. "17th June 2025" and "9 October 2021"
            // Any other format will result in the date attribute being set to "9999-01-01"
            var text = (sig.Content.First() as WText).Text;

            // Remove ordinal suffix from date if there is one
            Match match = Regex.Match(text, @"(\d+)(st|nd|rd|th)");
            if (match.Success)
                // Extract the numeric day and remove the suffix from the original string
                text = text.Replace(match.Value, match.Groups[1].Value);

            foreach (CultureInfo culture in languageService.Cultures)
            {
                // this DateTime parsing should really be done in the parsing stage, not the building stage
                var parsedDate = DateTime.TryParseExact(text, "d MMMM yyyy", culture, DateTimeStyles.None, out DateTime dateTime);
                if (parsedDate)
                {
                    dateString = dateTime.ToString("yyyy-MM-dd");
                    break;
                }
                // Date was not parsed so set to dummy value
                else
                {
                    dateString = "9999-01-01";
                }
            }
        }
        if (dateString is not null)
        {
            XmlElement date = CreateAndAppend("date", block);
            date.SetAttribute("date", dateString);
            AddInlines(date, sig.Content);
        }
        else
            AddInlines(block, sig.Content);
    }

}
