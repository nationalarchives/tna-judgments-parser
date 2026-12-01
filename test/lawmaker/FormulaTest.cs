using System.IO;
using System.Linq;
using System.Xml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Xunit;
using M = DocumentFormat.OpenXml.Math;

namespace UK.Gov.Legislation.Lawmaker
{
    public class FormulaTest
    {
        private const string Akn = "http://docs.oasis-open.org/legaldocml/ns/akn/3.0";

        private static M.OfficeMath Equation() =>
            new(new M.Fraction(
                new M.Numerator(new M.Run(new M.Text("A-B"))),
                new M.Denominator(new M.Run(new M.Text("A")))));

        private static Paragraph Text(string text) => new(new Run(new Text(text)));

        // numId 1: level 0 "(1)", level 1 "(a)" (indented). numId 2: "1." list items, indented further than numId 1.
        private static Paragraph Numbered(string text, int numId, int level) => new(
            new ParagraphProperties(new NumberingProperties(
                new NumberingLevelReference { Val = level }, new NumberingId { Val = numId })),
            new Run(new Text(text)));

        private static Paragraph Subsection(string text) => Numbered(text, 1, 0);
        private static Paragraph Para1(string text) => Numbered(text, 1, 1);
        private static Paragraph ListItem(string text) => Numbered(text, 2, 0);
        private static Paragraph SchProv1(string text) => Numbered(text, 3, 0);
        // "1" style heading line of a primary-legislation Prov1 (e.g. "1 Section heading")
        private static Paragraph Prov1Heading(string text) => Numbered(text, 4, 0);
        // "1." style num which begins the content line of a secondary-legislation Prov1
        private static Paragraph Prov1Num(string text) => Numbered(text, 3, 0);

        private static Level MakeLevel(int ilvl, NumberFormatValues format, string text, int left, int hanging) =>
            new(new StartNumberingValue { Val = 1 }, new NumberingFormat { Val = format }, new LevelText { Val = text },
                new PreviousParagraphProperties(new Indentation { Left = left.ToString(), Hanging = hanging.ToString() }))
            { LevelIndex = ilvl };

        private static Numbering MakeNumbering() => new(
            new AbstractNum(
                MakeLevel(0, NumberFormatValues.Decimal, "(%1)", 720, 720),
                MakeLevel(1, NumberFormatValues.LowerLetter, "(%2)", 1440, 720))
            { AbstractNumberId = 1 },
            new AbstractNum(MakeLevel(0, NumberFormatValues.Decimal, "%1.", 2880, 720)) { AbstractNumberId = 2 },
            new AbstractNum(MakeLevel(0, NumberFormatValues.Decimal, "%1.", 720, 720)) { AbstractNumberId = 3 },
            new AbstractNum(MakeLevel(0, NumberFormatValues.Decimal, "%1", 720, 720)) { AbstractNumberId = 4 },
            new NumberingInstance(new AbstractNumId { Val = 1 }) { NumberID = 1 },
            new NumberingInstance(new AbstractNumId { Val = 2 }) { NumberID = 2 },
            new NumberingInstance(new AbstractNumId { Val = 3 }) { NumberID = 3 },
            new NumberingInstance(new AbstractNumId { Val = 4 }) { NumberID = 4 });

        private static XmlDocument ParseBody(params Paragraph[] paragraphs) => ParseBodyAs(DocName.UKPUBB, paragraphs);

        private static XmlDocument ParseBodyAs(DocName docName, params Paragraph[] paragraphs)
        {
            using MemoryStream ms = new();
            using (WordprocessingDocument docx = WordprocessingDocument.Create(ms, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
            {
                MainDocumentPart main = docx.AddMainDocumentPart();
                Body body = new(paragraphs);
                body.AppendChild(new SectionProperties());
                main.Document = new DocumentFormat.OpenXml.Wordprocessing.Document(body);
                main.AddNewPart<StyleDefinitionsPart>().Styles = new Styles(
                    new DocDefaults(new RunPropertiesDefault(new RunPropertiesBaseStyle(
                        new RunFonts { Ascii = "Arial" }, new FontSize { Val = "22" }))),
                    new Style(new StyleName { Val = "Normal" }) { Type = StyleValues.Paragraph, Default = true, StyleId = "Normal" });
                main.AddNewPart<NumberingDefinitionsPart>().Numbering = MakeNumbering();
                main.Document.Save();
            }
            LegislationClassifier classifier = new(docName, null, null);
            LanguageService languageService = new(["en", "cy"]);
            string xml = Helper.Parse(ms.ToArray(), classifier, languageService).Xml;
            XmlDocument doc = new();
            doc.LoadXml(xml);
            return doc;
        }

        private static XmlNamespaceManager Ns(XmlDocument doc)
        {
            XmlNamespaceManager ns = new(doc.NameTable);
            ns.AddNamespace("a", Akn);
            ns.AddNamespace("m", "http://www.w3.org/1998/Math/MathML");
            ns.AddNamespace("ukl", "https://www.legislation.gov.uk/namespaces/UK-AKN");
            return ns;
        }

        [Fact]
        public void MathOnlyParagraphFollowedByWhere_IsFormulaHContainer()
        {
            XmlDocument doc = ParseBody(
                new Paragraph(Equation()),
                Text("where—"),
                Text("A is the test bit,"),
                Text("B is the other test bit."));
            var ns = Ns(doc);

            XmlElement formula = (XmlElement)doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns);
            Assert.NotNull(formula);

            XmlElement tblock = (XmlElement)formula.SelectSingleNode("a:content/a:tblock", ns);
            Assert.NotNull(tblock);
            Assert.Equal("formula", tblock.GetAttribute("class"));
            Assert.NotNull(tblock.SelectSingleNode("a:foreign/m:math", ns));

            XmlNodeList ps = formula.SelectNodes("a:content/a:p", ns);
            Assert.Single(ps);
            Assert.Equal("where—", ps[0].InnerText.Trim());

            // the equation is no longer an inline subFlow inside an unknownImport paragraph
            Assert.Empty(doc.SelectNodes("//a:subFlow", ns).Cast<XmlNode>());
            Assert.Empty(doc.SelectNodes("//a:p[@ukl:class='unknownImport']", ns).Cast<XmlNode>());
        }

        [Fact]
        public void MathOnlyParagraphWithoutWhere_IsFormulaWithOnlyTblock()
        {
            XmlDocument doc = ParseBody(new Paragraph(Equation()), Text("Some following text."));
            var ns = Ns(doc);

            XmlElement formula = (XmlElement)doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns);
            Assert.NotNull(formula);
            Assert.Empty(formula.SelectNodes("a:content/a:p", ns).Cast<XmlNode>());
        }

        [Fact]
        public void FormulaInSubsectionFollowedByPara1_IsInIntroOfSubsection()
        {
            XmlDocument doc = ParseBody(
                Subsection("this is a formula—"),
                new Paragraph(Equation()),
                Text("where—"),
                Para1("A is the first amount, and"),
                Para1("B is the second amount."),
                Subsection("test"));
            var ns = Ns(doc);

            XmlElement intro = (XmlElement)doc.SelectSingleNode("//a:subsection[1]/a:intro", ns);
            Assert.NotNull(intro);
            Assert.Equal(
                ["p", "tblock", "p"],
                intro.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName).ToArray());
            Assert.Equal("formula", ((XmlElement)intro.SelectSingleNode("a:tblock", ns)).GetAttribute("class"));
            Assert.NotNull(intro.SelectSingleNode("a:tblock/a:foreign/m:math", ns));
            Assert.Equal("where—", intro.SelectNodes("a:p", ns)[1].InnerText.Trim());

            XmlNodeList para1s = doc.SelectNodes("//a:subsection[1]/a:level[@class='para1']", ns);
            Assert.Equal(2, para1s.Count);
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
            Assert.Null(doc.SelectSingleNode("//a:blockList", ns));
        }

        [Fact]
        public void FormulaInSubsectionFollowedByList_UsesWhereAsListIntroduction()
        {
            XmlDocument doc = ParseBody(
                Subsection("this is a formula—"),
                new Paragraph(Equation()),
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Subsection("test"));
            var ns = Ns(doc);

            XmlElement content = (XmlElement)doc.SelectSingleNode("//a:subsection[1]/a:content", ns);
            Assert.NotNull(content);
            Assert.Equal(
                ["p", "tblock", "blockList"],
                content.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName).ToArray());

            XmlElement list = (XmlElement)content.SelectSingleNode("a:blockList", ns);
            Assert.Equal("where—", list.SelectSingleNode("a:listIntroduction", ns).InnerText.Trim());
            Assert.Equal(2, list.SelectNodes("a:item", ns).Count);
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
        }

        private static Paragraph Centered(Paragraph p)
        {
            p.PrependChild(new ParagraphProperties(new Justification { Val = JustificationValues.Center }));
            return p;
        }

        [Fact]
        public void CentredFormulaInSubsection_IsAbsorbedIntoSubsection()
        {
            XmlDocument doc = ParseBody(
                Subsection("this is a formula—"),
                Centered(new Paragraph(Equation())),
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Subsection("test"));
            var ns = Ns(doc);

            XmlElement content = (XmlElement)doc.SelectSingleNode("//a:subsection[1]/a:content", ns);
            Assert.NotNull(content);
            Assert.Equal(
                ["p", "tblock", "blockList"],
                content.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName).ToArray());
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
        }

        [Fact]
        public void CentredFormulaInSchedule_DoesNotEndTheSchedule()
        {
            XmlDocument doc = ParseBody(
                Subsection("An enacting provision."),
                Centered(Text("SCHEDULE 1")),
                Centered(Text("Formulae")),
                SchProv1("Test formulae as follows—"),
                Centered(new Paragraph(Equation())),
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Subsection("Another subparagraph."));
            var ns = Ns(doc);

            XmlElement schedule = (XmlElement)doc.SelectSingleNode("//a:hcontainer[@name='schedule']", ns);
            Assert.NotNull(schedule);
            Assert.NotNull(schedule.SelectSingleNode(".//a:tblock[@class='formula']", ns));
            Assert.NotNull(schedule.SelectSingleNode(".//a:blockList/a:listIntroduction", ns));
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
        }

        private static string[] ChildNames(XmlNode parent) =>
            parent.ChildNodes.OfType<XmlElement>().Select(e => e.LocalName).ToArray();

        // Prov1 > Prov2 > (formula, where—, blockList)

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FormulaInProv2OfProv1_FollowedByList(bool centred)
        {
            Paragraph equation = new(Equation());
            XmlDocument doc = ParseBody(
                Prov1Heading("Formula section"),
                Subsection("The amount is calculated as follows—"),
                centred ? Centered(equation) : equation,
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Subsection("Another subsection."),
                Prov1Heading("Next section"),
                Subsection("Next content."));
            var ns = Ns(doc);

            XmlNodeList prov1s = doc.SelectNodes("//a:body/a:*[@class='prov1']", ns);
            Assert.Equal(2, prov1s.Count);

            XmlNodeList prov2s = prov1s[0].SelectNodes("a:*[@class='prov2']", ns);
            Assert.Equal(2, prov2s.Count);
            Assert.Equal(["p", "tblock", "blockList"], ChildNames(prov2s[0].SelectSingleNode("a:content", ns)));
            Assert.Equal("where—", prov2s[0].SelectSingleNode("a:content/a:blockList/a:listIntroduction", ns).InnerText.Trim());
            Assert.Equal(2, prov2s[0].SelectNodes("a:content/a:blockList/a:item", ns).Count);

            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
            Assert.Null(doc.SelectSingleNode("//a:*[@class='unknownImport']", ns));
        }

        // Prov1 > Prov2 > (formula, where—) + Para1 children

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FormulaInProv2OfProv1_FollowedByPara1(bool centred)
        {
            Paragraph equation = new(Equation());
            XmlDocument doc = ParseBody(
                Prov1Heading("Formula section"),
                Subsection("The amount is calculated as follows—"),
                centred ? Centered(equation) : equation,
                Text("where—"),
                Para1("A is the first amount, and"),
                Para1("B is the second amount."),
                Subsection("Another subsection."),
                Prov1Heading("Next section"),
                Subsection("Next content."));
            var ns = Ns(doc);

            XmlNodeList prov1s = doc.SelectNodes("//a:body/a:*[@class='prov1']", ns);
            Assert.Equal(2, prov1s.Count);

            XmlNodeList prov2s = prov1s[0].SelectNodes("a:*[@class='prov2']", ns);
            Assert.Equal(2, prov2s.Count);
            XmlElement intro = (XmlElement)prov2s[0].SelectSingleNode("a:intro", ns);
            Assert.NotNull(intro);
            Assert.Equal(["p", "tblock", "p"], ChildNames(intro));
            Assert.Equal("where—", intro.SelectNodes("a:p", ns)[1].InnerText.Trim());
            Assert.Equal(2, prov2s[0].SelectNodes("a:level[@class='para1']", ns).Count);

            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
            Assert.Null(doc.SelectSingleNode("//a:blockList", ns));
        }

        // Prov1 with no Prov2 children: formula becomes part of the Prov1's own content

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FormulaDirectlyInProv1_IsInContentOfProv1(bool centred)
        {
            Paragraph equation = new(Equation());
            XmlDocument doc = ParseBody(
                Prov1Heading("Formula section"),
                Text("The amount is calculated as follows—"),
                centred ? Centered(equation) : equation,
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Prov1Heading("Next section"),
                Subsection("Next content."));
            var ns = Ns(doc);

            XmlNodeList prov1s = doc.SelectNodes("//a:body/a:*[@class='prov1']", ns);
            Assert.Equal(2, prov1s.Count);

            XmlElement content = (XmlElement)prov1s[0].SelectSingleNode("a:content", ns);
            Assert.NotNull(content);
            Assert.Equal(["p", "tblock", "blockList"], ChildNames(content));
            Assert.Empty(prov1s[0].SelectNodes("a:*[@class='prov2']", ns).Cast<XmlNode>());
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
        }

        // Secondary legislation: the Prov1 num starts the content line ("1. text"), headings are unnumbered

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FormulaInProv1OfSecondaryLegislation(bool centred)
        {
            Paragraph equation = new(Equation());
            XmlDocument doc = ParseBodyAs(
                DocName.SSI,
                Text("Formula regulation"),
                Prov1Num("The amount is calculated as follows—"),
                centred ? Centered(equation) : equation,
                Text("where—"),
                ListItem("A is the first amount, and"),
                ListItem("B is the second amount."),
                Text("Next regulation"),
                Prov1Num("Next content."));
            var ns = Ns(doc);

            XmlNodeList prov1s = doc.SelectNodes("//a:body/a:*[@class='prov1']", ns);
            Assert.Equal(2, prov1s.Count);
            Assert.Equal(["p", "tblock", "blockList"], ChildNames(prov1s[0].SelectSingleNode("a:content", ns)));
            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
        }

        [Fact]
        public void MathInsideTextParagraph_IsStillInline()
        {
            XmlDocument doc = ParseBody(new Paragraph(new Run(new Text("The value is ")), Equation()));
            var ns = Ns(doc);

            Assert.Null(doc.SelectSingleNode("//a:hcontainer[@name='formula']", ns));
            Assert.NotNull(doc.SelectSingleNode("//a:subFlow[@name='math']", ns));
        }
    }
}
