using System.Collections.Generic;

using UK.Gov.NationalArchives.CaseLaw.Model;

namespace UK.Gov.Legislation.Judgments;

internal interface IOutsideMetadata
{
    string ShortUriComponent { get; }

    Court? Court { get; }

    List<string> JurisdictionShortNames { get; }

    int? Year { get; }

    int? Number { get; }

    string Cite { get; }

    string Date { get; }

    string Name { get; }

    IEnumerable<IExternalAttachment> Attachments { get; }

    string SourceFormat { get; }

    List<string> CaseNumbers { get; }

    List<NationalArchives.CaseLaw.Model.Party> Parties { get; }

    List<ICategory> Categories { get; }

    string WebArchivingLink { get; }
}
