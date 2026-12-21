namespace UK.Gov.Legislation.Judgments;

internal interface IExternalAttachment
{
    string Type { get; }

    string Link { get; }
}
