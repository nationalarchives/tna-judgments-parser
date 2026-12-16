using UK.Gov.Legislation.Judgments;

namespace UK.Gov.NationalArchives.Judgments.Api;

internal class ExternalAttachmentWrapper : IExternalAttachment
{
    private ExternalAttachment Attachment { get; }

    internal ExternalAttachmentWrapper(ExternalAttachment attachment)
    {
        Attachment = attachment;
    }

    public string Type => Attachment.Name;

    public string Link => Attachment.Link;
}
