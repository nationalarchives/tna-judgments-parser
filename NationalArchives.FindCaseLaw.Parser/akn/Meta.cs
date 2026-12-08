using System.Collections.Generic;

namespace UK.Gov.Legislation.Judgments.AkomaNtoso;

public class Meta
{
    /// <summary>
    /// the name of the only child of the root <akomaNtoso> element
    /// but if it's "doc", then the value of the @name attribute
    /// e.g., 'judgment' or 'pressSummary'
    /// </summary>
    public string DocElementName { get; init; }

    public string WorkUri { get; init; }

    public string WorkDate { get; init; }

    public string WorkName { get; init; }

    public string UKCourt { get; init; }

    public string UKCite { get; init; }

    public IEnumerable<ExternalRef> ExternalAttachments { get; init; }
}
