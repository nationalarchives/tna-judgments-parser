#nullable enable

using System.IO;
using System.Xml;

using Backlog.Src;

using UK.Gov.Legislation.Judgments.AkomaNtoso;

namespace Backlog;

internal interface IStubBuilder
{
    string Build(StubMetadata stubMetadata);
}

internal class StubBuilder : IStubBuilder
{
    private const string AknNamespace = "http://docs.oasis-open.org/legaldocml/ns/akn/3.0";
    private const string UkNamespace = "https://caselaw.nationalarchives.gov.uk/akn";

    public string Build(StubMetadata stubMetadata)
    {
        var document = new XmlDocument();

        var root = CreateAndAppend("akomaNtoso", document);

        var main = CreateAndAppend("judgment", root);
        main.SetAttribute("name", stubMetadata.Type.ToString().ToLower());

        Meta(main, stubMetadata);
        Body(main);

        return Serialize(document);
    }

    private static XmlElement CreateAndAppend(string name, XmlNode parent)
    {
        var document = parent as XmlDocument ?? parent.OwnerDocument!;
        var e = document.CreateElement(name, AknNamespace);
        parent.AppendChild(e);
        return e;
    }

    private static void Meta(XmlElement judgment, StubMetadata stubMetadata)
    {
        var meta = CreateAndAppend("meta", judgment);

        Lifecycle(meta, stubMetadata);
        References(meta, stubMetadata);
        Proprietary(meta, stubMetadata);
    }

    private static void Lifecycle(XmlElement meta, StubMetadata stubMetadata)
    {
        if (stubMetadata.Date.Date == Metadata.DummyDate)
        {
            return;
        }

        var lifecycle = CreateAndAppend("lifecycle", meta);
        lifecycle.SetAttribute("source", "#");

        var eventRef = CreateAndAppend("eventRef", lifecycle);
        eventRef.SetAttribute("date", stubMetadata.Date.Date);
        eventRef.SetAttribute("refersTo", "#" + Metadata.MakeDateId(stubMetadata.Date));
        eventRef.SetAttribute("source", "#");
    }

    private static void References(XmlElement meta, StubMetadata stubMetadata)
    {
        var references = CreateAndAppend("references", meta);
        references.SetAttribute("source", "#tna");

        var tna = CreateAndAppend("TLCOrganization", references);
        tna.SetAttribute("eId", "tna");
        tna.SetAttribute("href", "https://www.nationalarchives.gov.uk/");
        tna.SetAttribute("showAs", "The National Archives");

        var tlcOrg = CreateAndAppend("TLCOrganization", references);
        tlcOrg.SetAttribute("eId", Metadata.MakeCourtId(stubMetadata.Court));
        tlcOrg.SetAttribute("href", stubMetadata.Court.URL);
        tlcOrg.SetAttribute("showAs", stubMetadata.Court.Name);

        if (stubMetadata.Date.Date != Metadata.DummyDate)
        {
            var tlcEvent = CreateAndAppend("TLCEvent", references);
            tlcEvent.SetAttribute("eId", Metadata.MakeDateId(stubMetadata.Date));
            tlcEvent.SetAttribute("href", "#");
            tlcEvent.SetAttribute("showAs", stubMetadata.Date.Name);
        }
    }

    private static void Proprietary(XmlElement meta, StubMetadata stubMetadata)
    {
        var proprietary = CreateAndAppend("proprietary", meta);
        proprietary.SetAttribute("xmlns:uk", UkNamespace);
        proprietary.SetAttribute("source", "#");

        CreateAndAppendUk(proprietary, "court", stubMetadata.Court.Code);

        foreach (var jurisdiction in stubMetadata.Jurisdictions)
        {
            CreateAndAppendUk(proprietary, "jurisdiction", jurisdiction.ShortName);
        }

        if (stubMetadata.Year.HasValue)
        {
            CreateAndAppendUk(proprietary, "year", stubMetadata.Year.Value.ToString());
        }

        if (stubMetadata.Number.HasValue)
        {
            CreateAndAppendUk(proprietary, "number", stubMetadata.Number.Value.ToString());
        }

        foreach (var caseNo in stubMetadata.CaseNumbers)
        {
            CreateAndAppendUk(proprietary, "caseNumber", caseNo);
        }

        foreach (var pty in stubMetadata.Parties)
        {
            var party = CreateAndAppendUk(proprietary, "party", pty.Name);
            party.SetAttribute("role", pty.Role.ShowAs());
        }

        foreach (var cat in stubMetadata.Categories)
        {
            var category = CreateAndAppendUk(proprietary, "category", cat.Name);
            if (cat.Parent is not null)
            {
                category.SetAttribute("parent", cat.Parent);
            }
        }

        if (!string.IsNullOrWhiteSpace(stubMetadata.Cite))
        {
            CreateAndAppendUk(proprietary, "cite", stubMetadata.Cite);
        }

        if (!string.IsNullOrWhiteSpace(stubMetadata.WebArchivingLink))
        {
            CreateAndAppendUk(proprietary, "webarchiving", stubMetadata.WebArchivingLink);
        }

        CreateAndAppendUk(proprietary, "sourceFormat", stubMetadata.SourceFormat);
        CreateAndAppendUk(proprietary, "parser", Metadata.GetParserVersion());
    }

    private static XmlElement CreateAndAppendUk(XmlElement proprietary, string name, string value)
    {
        var document = proprietary.OwnerDocument;
        var e = document.CreateElement("uk", name, UkNamespace);
        proprietary.AppendChild(e);

        e.AppendChild(document.CreateTextNode(value));
        return e;
    }

    private static void Body(XmlElement judgment)
    {
        CreateAndAppend("header", judgment);
        var body = CreateAndAppend("judgmentBody", judgment);
        var decision = CreateAndAppend("decision", body);
        CreateAndAppend("p", decision);
    }

    private static string Serialize(XmlDocument document)
    {
        using MemoryStream stream = new();
        Serializer.Serialize(document, stream);
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
