using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml;

using judgments.src.akn;

using UK.Gov.NationalArchives.CaseLaw.Model;

namespace UK.Gov.Legislation.Judgments.AkomaNtoso;

internal class Metadata
{
    public const string ukns = "https://caselaw.nationalarchives.gov.uk/akn";

    private const string ns = Builder.ns;

    public const string DummyDate = "1000-01-01";

    public static string GetParserVersion()
    {
        var version = Assembly.GetCallingAssembly()
                              .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
                              .FirstOrDefault() as AssemblyInformationalVersionAttribute;
        return version?.InformationalVersion;
    }

    private static string MakeCourtId(string code)
    {
        return code?.ToLower();
    }

    internal static string MakeCourtId(Court? court)
    {
        return MakeCourtId(court?.Code);
    }

    internal static string MakeCourtId(ICourtType court)
    {
        return MakeCourtId(court.Code);
    }

    internal static string MakeDateId(INamedDate date)
    {
        return date?.Name.ToLower();
    }

    private static XmlElement Append(XmlDocument doc, XmlElement parent, string name)
    {
        var e = doc.CreateElement(name, ns);
        parent.AppendChild(e);
        return e;
    }

    private static XmlElement Append(XmlElement parent, string name)
    {
        return Append(parent.OwnerDocument, parent, name);
    }

    public static XmlElement make(XmlDocument doc, IJudgment judgment, IMetadata metadata, bool includeReferences)
    {
        var mainDate = metadata.Date;
        var court = metadata.Court;

        var meta = doc.CreateElement("meta", ns);

        var identification = Append(doc, meta, "identification");
        identification.SetAttribute("source", "#tna");

        var work = Append(doc, identification, "FRBRWork");
        var workThis = Append(doc, work, "FRBRthis");
        workThis.SetAttribute("value", metadata.WorkThis);
        var workURI = Append(doc, work, "FRBRuri");
        workURI.SetAttribute("value", metadata.WorkURI);
        var workDate = Append(doc, work, "FRBRdate");
        workDate.SetAttribute("date", mainDate?.Date ?? DummyDate);
        workDate.SetAttribute("name", mainDate is null ? "dummy" : mainDate.Name);
        var workAuthor = Append(doc, work, "FRBRauthor");
        workAuthor.SetAttribute("href", "#" + MakeCourtId(court));
        var workCountry = Append(doc, work, "FRBRcountry");
        workCountry.SetAttribute("value", "GB-UKM");
        if (includeReferences)
        {
            var workNumber = Append(doc, work, "FRBRnumber");
            workNumber.SetAttribute("value", metadata.Number.ToString());
        }

        if (metadata.Name is not null)
        {
            var workName = Append(doc, work, "FRBRname");
            workName.SetAttribute("value", metadata.Name);
        }

        var expression = Append(doc, identification, "FRBRExpression");
        var expThis = Append(doc, expression, "FRBRthis");
        expThis.SetAttribute("value", metadata.ExpressionThis);
        var expURI = Append(doc, expression, "FRBRuri");
        expURI.SetAttribute("value", metadata.ExpressionUri);
        var expDate = Append(doc, expression, "FRBRdate");
        expDate.SetAttribute("date", mainDate?.Date ?? DummyDate);
        expDate.SetAttribute("name", mainDate is null ? "dummy" : mainDate.Name);
        var expAuthor = Append(doc, expression, "FRBRauthor");
        expAuthor.SetAttribute("href", "#" + MakeCourtId(court));
        var expLanguage = Append(doc, expression, "FRBRlanguage");
        expLanguage.SetAttribute("language", "eng");

        var manifestation = Append(doc, identification, "FRBRManifestation");
        var maniThis = Append(doc, manifestation, "FRBRthis");
        maniThis.SetAttribute("value", metadata.ManifestationThis);
        var maniURI = Append(doc, manifestation, "FRBRuri");
        maniURI.SetAttribute("value", metadata.ManifestationUri);
        var maniDate = Append(doc, manifestation, "FRBRdate");
        maniDate.SetAttribute("date", DateTime.UtcNow.ToString("s"));
        maniDate.SetAttribute("name", "transform");
        var maniAuthor = Append(doc, manifestation, "FRBRauthor");
        maniAuthor.SetAttribute("href", "#tna");
        var maniFormat = Append(doc, manifestation, "FRBRformat");
        var formatValue = metadata.ManifestationThis.EndsWith("/data.akn") ? "application/akn+xml" : "application/xml";
        maniFormat.SetAttribute("value", formatValue);

        if (includeReferences)
        {
            var allDocDates = Util.Descendants<IDocDate>(judgment);

            IEnumerable<IDocDate> uniqueDocDates = allDocDates
                                                   .GroupBy(date => ((IDate)date).Date).Select(x => x.First())
                                                   .OrderBy(date => ((IDate)date).Date);
            if (uniqueDocDates.Any())
            {
                var lifecycle = Append(doc, meta, "lifecycle");
                lifecycle.SetAttribute("source", "#");
                foreach (var d in uniqueDocDates)
                {
                    var eventRef = Append(doc, lifecycle, "eventRef");
                    eventRef.SetAttribute("date", ((IDate)d).Date);
                    eventRef.SetAttribute("refersTo", "#" + MakeDateId(d));
                    eventRef.SetAttribute("source", "#");
                }
            }

            IEnumerable<IDocDate> uniqueDocDateNames = allDocDates
                                                       .Where(date => !string.IsNullOrEmpty(date.Name))
                                                       .GroupBy(date => date.Name).Select(x => x.First())
                                                       .OrderBy(date => ((IDate)date).Date);

            var references = Append(doc, meta, "references");
            references.SetAttribute("source", "#tna");

            if (court is not null)
            {
                var tldOrg = Append(doc, references, "TLCOrganization");
                tldOrg.SetAttribute("eId", MakeCourtId(court));
                tldOrg.SetAttribute("href", court.URL);
                tldOrg.SetAttribute("showAs", court.Name);
            }

            var tna = Append(doc, references, "TLCOrganization");
            tna.SetAttribute("eId", "tna");
            tna.SetAttribute("href", "https://www.nationalarchives.gov.uk/");
            tna.SetAttribute("showAs", "The National Archives");

            foreach (var d in uniqueDocDateNames)
            {
                var tlcEvent = Append(doc, references, "TLCEvent");
                tlcEvent.SetAttribute("eId", MakeDateId(d));
                tlcEvent.SetAttribute("href", "#");
                tlcEvent.SetAttribute("showAs", d.Name);
            }

            var parties = Util.Descendants<IParty>(judgment.Header);
            parties = parties.Where(party => !party.Suppress);
            IDictionary<string, IParty> uniqueParties = new Dictionary<string, IParty>();
            foreach (var party in parties)
            {
                uniqueParties.TryAdd(party.Id, party);
            }

            foreach (var party in uniqueParties.Values)
            {
                var tlcPerson = Append(doc, references, "TLCPerson");
                tlcPerson.SetAttribute("eId", party.Id);
                tlcPerson.SetAttribute("href", "");
                tlcPerson.SetAttribute("showAs", party.Name);
            }

            ISet<PartyRole> roles = new HashSet<PartyRole>();
            foreach (var party in parties)
            {
                if (party.Role.HasValue)
                {
                    roles.Add(party.Role.Value);
                }
            }

            foreach (var role in roles)
            {
                var tlcRole = Append(doc, references, "TLCRole");
                tlcRole.SetAttribute("eId", role.EId());
                tlcRole.SetAttribute("href", "");
                tlcRole.SetAttribute("showAs", role.ShowAs());
            }

            var judges = Util.Descendants<IJudge>(judgment.Header);
            foreach (var judge in judges)
            {
                var tlcPerson = Append(doc, references, "TLCPerson");
                tlcPerson.SetAttribute("eId", judge.Id);
                tlcPerson.SetAttribute("href", "/" + judge.Id);
                tlcPerson.SetAttribute("showAs", judge.Name);
            }

            foreach (var lawyer in Util.Descendants<ILawyer>(judgment.Header))
            {
                var tlcPerson = Append(doc, references, "TLCPerson");
                tlcPerson.SetAttribute("eId", lawyer.Id);
                tlcPerson.SetAttribute("href", "/" + lawyer.Id);
                tlcPerson.SetAttribute("showAs", lawyer.Name);
            }

            var locations = Util.Descendants<ILocation>(judgment.Header);
            foreach (var loc in locations)
            {
                var tlcLocation = Append(doc, references, "TLCLocation");
                tlcLocation.SetAttribute("eId", loc.Id);
                tlcLocation.SetAttribute("href", "/" + loc.Id);
                tlcLocation.SetAttribute("showAs", loc.Name);
            }

            foreach (var jd in metadata.Jurisdictions.Where(j => !j.Overridden))
            {
                var tlcConcept = Append(references, "TLCConcept");
                tlcConcept.SetAttribute("eId", jd.Id);
                tlcConcept.SetAttribute("href", "/" + jd.Id.Replace('-', '/'));
                tlcConcept.SetAttribute("showAs", jd.LongName);
                tlcConcept.SetAttribute("shortForm", jd.ShortName);
            }

            var proprietary = Append(doc, meta, "proprietary");
            proprietary.SetAttribute("source", "#");

            if (court is not null)
            {
                var courtt = doc.CreateElement("uk", "court", ukns);
                proprietary.AppendChild(courtt);
                courtt.AppendChild(doc.CreateTextNode(court.Code));
            }

            if (metadata.Year is not null)
            {
                var year = doc.CreateElement("uk", "year", ukns);
                proprietary.AppendChild(year);
                year.AppendChild(doc.CreateTextNode(metadata.Year.ToString()));
            }

            if (metadata.Number is not null)
            {
                var number = doc.CreateElement("uk", "number", ukns);
                proprietary.AppendChild(number);
                number.AppendChild(doc.CreateTextNode(metadata.Number.ToString()));
            }

            if (metadata.Cite is not null)
            {
                var cite = doc.CreateElement("uk", "cite", ukns);
                proprietary.AppendChild(cite);
                cite.AppendChild(doc.CreateTextNode(metadata.Cite));
            }


            foreach (var caseNo in metadata.CaseNos())
            {
                proprietary.AddProprietaryField("caseNumber", caseNo);
            }

            foreach (var jd in metadata.Jurisdictions)
            {
                var juris = doc.CreateElement("uk", "jurisdiction", ukns);
                proprietary.AppendChild(juris);
                juris.AppendChild(doc.CreateTextNode(jd.ShortName));
            }

            if (metadata is IMetadataExtended extended)
            {
                proprietary.AddProprietaryFields(extended);
            }

            if (true)
            {
                var parser = doc.CreateElement("uk", "parser", ukns);
                proprietary.AppendChild(parser);
                parser.AppendChild(doc.CreateTextNode(GetParserVersion()));
            }

            if (judgment.Metadata.ExternalAttachments is not null)
            {
                foreach (var tuple in judgment.Metadata.ExternalAttachments.Select((attachment, i) => new { i, attachment }))
                {
                    var hasAttachment = Append(doc, references, "hasAttachment");
                    var href = tuple.attachment.Link ?? "/" + metadata.ShortUriComponent + "/attachment/" + (tuple.i + 1) + ".pdf";
                    hasAttachment.SetAttribute("href", href);
                    hasAttachment.SetAttribute("showAs", tuple.attachment.Type);
                }
            }
        }

        var styles = metadata.CSSStyles();
        if (styles is not null)
        {
            var presentation = Append(doc, meta, "presentation");
            presentation.SetAttribute("source", "#");
            var style = doc.CreateElement("style", "http://www.w3.org/1999/xhtml");
            presentation.AppendChild(style);
            style.AppendChild(doc.CreateTextNode("\n"));
            var css = CSS.Serialize(styles);
            style.AppendChild(doc.CreateTextNode(css));
        }

        return meta;
    }
}
