using System.Collections.Generic;

using UK.Gov.NationalArchives.CaseLaw.Model;

namespace UK.Gov.NationalArchives.Judgments.Api;

public class Extensions
{
    public string SourceFormat { get; set; }

    public List<string> CaseNumbers { get; set; }

    public List<Party> Parties { get; set; }

    public List<ICategory> Categories { get; set; }

    public required string WebArchivingLink { get; init; }
}
