#nullable enable

using System.Collections.Generic;
using System.Linq;

using DocumentFormat.OpenXml.Packaging;

using UK.Gov.NationalArchives.CaseLaw.Model;

namespace UK.Gov.Legislation.Judgments.Parse;

internal class WMetadataWithOutsideMetadata(MainDocumentPart main, Judgment judgment, IOutsideMetadata outside)
    : WMetadata(main, judgment, outside.Attachments), IMetadataExtended
{
    public override Court? Court => outside.Court ?? base.Court;

    public override IEnumerable<IDocJurisdiction> Jurisdictions
    {
        get
        {
            if (outside.JurisdictionShortNames.Count == 0)
            {
                return base.Jurisdictions;
            }

            // Enumerate array to speed up searches by preventing downstream calculations reoccurring
            var jurisdictionsFoundInDoc = base.Jurisdictions.ToArray();

            var areAllJurisdictionsFoundInDocInOutsideMetadata = jurisdictionsFoundInDoc
                .All(jurisdictionFromDoc => outside.JurisdictionShortNames.Contains(jurisdictionFromDoc.ShortName));

            if (!areAllJurisdictionsFoundInDocInOutsideMetadata)
            {
                throw new MetadataConflictException(
                    "Jurisdictions found in document are missing in supplied outside metadata");
            }

            // Combine outside and doc-provided metadata, returning jurisdictions found in doc where possible
            var combinedJurisdictions = new List<IDocJurisdiction>();
            foreach (var outsideJurisdictionShortName in outside.JurisdictionShortNames)
            {
                var match = jurisdictionsFoundInDoc.SingleOrDefault(j => j.ShortName == outsideJurisdictionShortName);

                combinedJurisdictions.Add(match
                    ?? new OutsideJurisdiction { ShortName = outsideJurisdictionShortName });
            }

            return combinedJurisdictions;
        }
    }

    public override int? Year => outside.Year ?? base.Year;

    public override int? Number => outside.Number ?? base.Number;

    public override string? Cite => outside.Cite ?? base.Cite;

    public override string? ShortUriComponent => outside.ShortUriComponent ?? base.ShortUriComponent;

    public override INamedDate? Date
    {
        get
        {
            if (outside.Date is null)
            {
                return base.Date;
            }

            return new WNamedDate
            {
                Date = outside.Date,
                Name = MakeDateName(Court)
            };
        }
    }

    private static string MakeDateName(Court? court)
    {
        if (court is null)
        {
            return "judgment";
        }

        if (court.Code.StartsWith("UKUT"))
        {
            return "decision";
        }

        if (court.Code.StartsWith("UKFTT") || court.Code.StartsWith("FTT"))
        {
            return "decision";
        }

        return "judgment";
    }

    public override string Name => outside.Name ?? base.Name;

    public string SourceFormat => outside.SourceFormat;

    public List<string> CaseNumbers => outside.CaseNumbers;

    public override IEnumerable<string> CaseNos()
    {
        if (outside.CaseNumbers != null && outside.CaseNumbers.Count != 0)
        {
            return outside.CaseNumbers;
        }

        return base.CaseNos();
    }

    public List<NationalArchives.CaseLaw.Model.Party> Parties => outside.Parties;

    public List<ICategory> Categories => outside.Categories;

    public string WebArchivingLink => outside.WebArchivingLink;
}
