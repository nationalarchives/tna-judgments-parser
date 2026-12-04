using System.Linq;
using System.Xml;

namespace UK.Gov.Legislation.Judgments.AkomaNtoso;

public class MetadataExtractor
{
    public static Meta Extract(XmlDocument judgment)
    {
        var nsmgr = new XmlNamespaceManager(judgment.NameTable);
        nsmgr.AddNamespace("akn", Builder.ns);
        nsmgr.AddNamespace("uk", Metadata.ukns);
        var docName = (judgment.SelectSingleNode("/akn:akomaNtoso/akn:*", nsmgr) as XmlElement).LocalName;
        if (docName == "doc")
        {
            docName = judgment.SelectSingleNode("/akn:akomaNtoso/akn:*/@name", nsmgr).Value;
        }

        var uri = judgment
                  .SelectSingleNode(
                      "/akn:akomaNtoso/akn:*/akn:meta/akn:identification/akn:FRBRWork/akn:FRBRthis/@value", nsmgr)
                  ?.Value;
        if (string.IsNullOrEmpty(uri))
        {
            uri = null;
        }

        var date = judgment
                   .SelectSingleNode(
                       "/akn:akomaNtoso/akn:*/akn:meta/akn:identification/akn:FRBRWork/akn:FRBRdate/@date", nsmgr)
                   ?.Value;
        if (date == Metadata.DummyDate)
        {
            date = null;
        }

        return new Meta
        {
            DocElementName = docName,
            WorkUri = uri,
            WorkDate = date,
            WorkName =
                judgment.SelectSingleNode(
                    "/akn:akomaNtoso/akn:*/akn:meta/akn:identification/akn:FRBRWork/akn:FRBRname/@value", nsmgr)?.Value,
            UKCourt =
                judgment.SelectSingleNode("/akn:akomaNtoso/akn:*/akn:meta/akn:proprietary/uk:court", nsmgr)?.InnerText,
            UKCite = judgment.SelectSingleNode("/akn:akomaNtoso/akn:*/akn:meta/akn:proprietary/uk:cite", nsmgr)
                             ?.InnerText,
            ExternalAttachments = judgment
                                  .SelectNodes("/akn:akomaNtoso/akn:*/akn:meta/akn:references/akn:hasAttachment", nsmgr)
                                  .Cast<XmlNode>()
                                  .Select(e => new ExternalRef
                                  {
                                      Href = e.Attributes["href"].Value,
                                      ShowAs = e.Attributes["showAs"]?.Value
                                  })
        };
    }
}
