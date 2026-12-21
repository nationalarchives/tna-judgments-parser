using System;
using System.Collections.Generic;
using System.Linq;

namespace UK.Gov.Legislation.Judgments.AkomaNtoso;

internal class AttachmentMetadata : IMetadata
{
    private AttachmentType Type { get; }

    private readonly IMetadata prototype;

    private readonly int n;

    internal AttachmentMetadata(AttachmentType type, IMetadata prototype, int n)
    {
        Type = type;
        this.prototype = prototype;
        this.n = n;
    }

    public Court? Court => prototype.Court;

    public IEnumerable<IDocJurisdiction> Jurisdictions => prototype.Jurisdictions;

    public int? Year => prototype.Year;

    public int? Number => prototype.Number;

    public string Cite => prototype.Cite;

    private string Extension => "/" + Enum.GetName(typeof(AttachmentType), Type).ToLower() + "/" + n;

    public string ShortUriComponent => prototype.ShortUriComponent + Extension;

    public string WorkThis => prototype.WorkURI + Extension;
    public string WorkURI => prototype.WorkURI;

    public string ExpressionThis => prototype.ExpressionUri + Extension;
    public string ExpressionUri => prototype.ExpressionUri;

    public string ManifestationThis => prototype.ExpressionUri + Extension + "/data.xml";
    public string ManifestationUri => prototype.ManifestationUri;

    public INamedDate Date => prototype.Date;

    public string Name => null;

    public IEnumerable<string> CaseNos()
    {
        return Enumerable.Empty<string>();
    }

    internal Dictionary<string, Dictionary<string, string>> Styles { private get; init; }

    public Dictionary<string, Dictionary<string, string>> CSSStyles()
    {
        return Styles;
    }

    public IEnumerable<IExternalAttachment> ExternalAttachments => Enumerable.Empty<IExternalAttachment>();
}
