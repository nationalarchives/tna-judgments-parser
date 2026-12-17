using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using DocumentFormat.OpenXml.Packaging;

using Microsoft.Extensions.Logging;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.NationalArchives.CaseLaw.Parse;

using DOCX = UK.Gov.Legislation.Judgments.DOCX;

namespace UK.Gov.NationalArchives.CaseLaw.PressSummaries;

internal class Resource : IResource
{
    public ResourceType Type { get; init; }

    public string ID { get; init; }

    public string URI { get; init; }

    public string ShowAs { get; init; }

    public string ShortForm { get; init; }
}

internal class Metadata : IAknMetadata
{
    private static readonly ICitations Citations = new Citations();

    private readonly IResource UKSC = new Resource
    {
        ID = "uksc",
        URI = Courts.SupremeCourt.URL,
        ShowAs = Courts.SupremeCourt.Name
    };

    private readonly IResource UKPC = new Resource
    {
        ID = "ukpc",
        URI = Courts.PrivyCouncil.URL,
        ShowAs = Courts.PrivyCouncil.Name
    };

    public IResource Source { get; } = new Resource
    {
        ID = "tna",
        URI = "https://www.nationalarchives.gov.uk",
        ShowAs = "The National Archives"
    };

    public IResource Author { get; }

    internal string ShortUriComponent { get; }

    public string WorkURI => "https://caselaw.nationalarchives.gov.uk/id/" + ShortUriComponent;

    public string ExpressionURI => "https://caselaw.nationalarchives.gov.uk/" + ShortUriComponent;

    public INamedDate Date { get; }

    public string Name { get; }

    internal string DocType { get; init; }

    public IList<IResource> References = new List<IResource>();
    IEnumerable<IResource> IAknMetadata.References => References;

    public string ProprietaryNamespace => "https://caselaw.nationalarchives.gov.uk/akn";

    public IList<Tuple<string, string>> Proprietary { get; }

    public Dictionary<string, Dictionary<string, string>> CSSStyles { get; }

    private static readonly ILogger logger = Logging.Factory.CreateLogger<Metadata>();

    internal Metadata(MainDocumentPart main, List<IBlock> contents)
    {
        Proprietary = new List<Tuple<string, string>>();
        var date = Util.Descendants<WDocDate>(contents).FirstOrDefault();
        if (date is not null)
        {
            Date = new WNamedDate
            {
                Name = "release",
                Date = date.Date
            };
            logger.LogInformation("date is {0}", date.Date);
        }
        else
        {
            logger.LogWarning("date is null");
        }

        Name = MakeName(contents);
        if (Name is null)
        {
            logger.LogWarning("name is null");
        }
        else
        {
            logger.LogInformation("name is {0}", Name);
        }

        var docType = Util.Descendants<WDocType1>(contents).FirstOrDefault();
        if (docType is not null)
        {
            DocType = docType.Name();
            logger.LogInformation("doc type is {0}", DocType);
        }
        else
        {
            var docType1 = Util.Descendants<WDocType2>(contents).FirstOrDefault();
            if (docType1 is not null)
            {
                DocType = docType1.Name();
                logger.LogInformation("doc type is {0}", DocType);
            }
            else
            {
                logger.LogWarning("doc type is null");
            }
        }

        var cite = Util.Descendants<WNeutralCitation>(contents).FirstOrDefault()?.Text
            ?? Util.Descendants<WNeutralCitation2>(contents).FirstOrDefault()?.Text;

        if (cite is not null)
        {
            var normalized = Citations.Normalize(cite);
            var judgmentUriComponent = Citations.MakeUriComponent(normalized);
            ShortUriComponent = judgmentUriComponent + "/press-summary/1";
            logger.LogInformation("uri is {0}", ShortUriComponent);

            var match = Regex.Match(normalized, @"\[(\d{4})\] UKSC \d");
            if (match.Success)
            {
                Author = UKSC;
                Proprietary.Add(new Tuple<string, string>("court", Courts.SupremeCourt.Code));
                Proprietary.Add(new Tuple<string, string>("year", match.Groups[1].Value));
            }
            else
            {
                match = Regex.Match(normalized, @"\[(\d{4})\] UKPC \d");
                if (match.Success)
                {
                    Author = UKPC;
                    Proprietary.Add(new Tuple<string, string>("court", Courts.PrivyCouncil.Code));
                    Proprietary.Add(new Tuple<string, string>("year", match.Groups[1].Value));
                }
            }

            var judgmentUri = "https://caselaw.nationalarchives.gov.uk/id/" + judgmentUriComponent;
            Proprietary.Add(new Tuple<string, string>("summaryOf", judgmentUri));
            Proprietary.Add(new Tuple<string, string>("summaryOfCite", cite));
        }
        else
        {
            logger.LogWarning("uri is null");
        }

        Proprietary.Add(new Tuple<string, string>("parser",
            Legislation.Judgments.AkomaNtoso.Metadata.GetParserVersion()));
        CSSStyles = DOCX.CSS.Extract(main, "#main");

        foreach (IJudge judge in Util.Descendants<WJudge>(contents))
        {
            var resource = new Resource
            {
                Type = ResourceType.Person,
                ID = judge.Id,
                ShowAs = judge.Name
            };
            References.Add(resource);
        }
    }

    private static string MakeName(IEnumerable<IBlock> contents)
    {
        var title = Util.Descendants<IInline>(contents)
                        .Where(i => i is WDocTitle || i is WDocTitle2)
                        .Select(dt =>
                        {
                            if (dt is WDocTitle dt1)
                            {
                                return dt1.Text;
                            }

                            if (dt is WDocTitle2 dt2)
                            {
                                return IInline.ToString(dt2.Contents);
                            }

                            throw new Exception();
                        })
                        .FirstOrDefault();
        if (title is null)
        {
            return null;
        }

        title = title
                .Replace("(Appellant)", "")
                .Replace("(Appellants)", "")
                .Replace("(Appellant and Cross-Respondent)", "")
                .Replace("(Respondent)", "")
                .Replace("(Respondents)", "")
                .Replace("(Respondent and Cross-Appellant)", "");
        title = Regex.Replace(title, @"\s+", " ").Trim();
        return "Press Summary of " + title;
    }
}

internal class CombinedMetadata : IAknMetadata
{
    private static readonly ICitations Citations = new Citations();

    private Metadata InternalMetadata { get; }

    private IOutsideMetadata ExternalMetadata { get; }

    internal CombinedMetadata(Metadata intMeta, IOutsideMetadata extMeta)
    {
        InternalMetadata = intMeta;
        ExternalMetadata = extMeta;

        /* set ShortUriComponent */
        if (extMeta.ShortUriComponent is not null)
        {
            ShortUriComponent = extMeta.ShortUriComponent;
        }
        else if (extMeta.Cite is not null)
        {
            ShortUriComponent = Citations.MakeUriComponent(extMeta.Cite) + "/press-summary/1";
        }
        else
        {
            ShortUriComponent = intMeta.ShortUriComponent;
        }

        /* set Proprietary */
        var court = extMeta.Court?.Code ?? intMeta.Proprietary.Where(t => t.Item1 == "court")
                                                  .Select(t => t.Item2)
                                                  .FirstOrDefault();
        var year = ShortUriComponent is not null ? Citations.YearFromUriComponent(ShortUriComponent).ToString() : null;
        var summaryOfCite = extMeta.Cite ?? intMeta.Proprietary.Where(t => t.Item1 == "summaryOfCite")
                                                   .Select(t => t.Item2)
                                                   .FirstOrDefault();
        string summaryOf;
        if (extMeta.Cite is not null)
        {
            summaryOf = "https://caselaw.nationalarchives.gov.uk/id/" + Citations.MakeUriComponent(extMeta.Cite);
        }
        else if (extMeta.ShortUriComponent is not null)
        {
            summaryOf = "https://caselaw.nationalarchives.gov.uk/id/"
                + extMeta.ShortUriComponent.Substring(0, extMeta.ShortUriComponent.IndexOf("/press-summary"));
        }
        else
        {
            summaryOf = intMeta.Proprietary.Where(t => t.Item1 == "summaryOf")
                               .Select(t => t.Item2)
                               .FirstOrDefault();
        }

        Proprietary = new List<Tuple<string, string>>();
        if (court is not null)
        {
            Proprietary.Add(new Tuple<string, string>("court", court));
        }

        if (year is not null)
        {
            Proprietary.Add(new Tuple<string, string>("year", year));
        }

        if (summaryOf is not null)
        {
            Proprietary.Add(new Tuple<string, string>("summaryOf", summaryOf));
        }

        if (summaryOfCite is not null)
        {
            Proprietary.Add(new Tuple<string, string>("summaryOfCite", summaryOfCite));
        }

        Proprietary.Add(new Tuple<string, string>("parser",
            Legislation.Judgments.AkomaNtoso.Metadata.GetParserVersion()));
    }

    public IResource Source => InternalMetadata.Source;

    public IResource Author => InternalMetadata.Author;

    private string ShortUriComponent { get; }

    public string WorkURI => "https://caselaw.nationalarchives.gov.uk/id/" + ShortUriComponent;

    public string ExpressionURI => "https://caselaw.nationalarchives.gov.uk/" + ShortUriComponent;

    public INamedDate Date => ExternalMetadata.Date is not null
        ? new WNamedDate
        {
            Name = "release",
            Date = ExternalMetadata.Date
        }
        : InternalMetadata.Date;

    public string Name => ExternalMetadata.Name ?? InternalMetadata.Name;

    public IEnumerable<IResource> References => InternalMetadata.References;

    public string ProprietaryNamespace => InternalMetadata.ProprietaryNamespace;

    public IList<Tuple<string, string>> Proprietary { get; init; }

    public Dictionary<string, Dictionary<string, string>> CSSStyles => InternalMetadata.CSSStyles;
}
