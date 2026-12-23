using System;
using System.Collections.Generic;
using System.Linq;

using DocumentFormat.OpenXml.Packaging;

using Microsoft.Extensions.Logging;

using UK.Gov.Legislation.Judgments;
using UK.Gov.Legislation.Judgments.Parse;
using UK.Gov.Legislation.Judgments.Parse.UKSC;
using UK.Gov.NationalArchives.CaseLaw.UKSC;
using UK.Gov.NationalArchives.Enrichment;

using AttachmentPair =
    System.Tuple<DocumentFormat.OpenXml.Packaging.WordprocessingDocument, UK.Gov.Legislation.Judgments.AttachmentType>;
using PartyEnricher = UK.Gov.Legislation.Judgments.Parse.UKSC.PartyEnricher;

namespace UK.Gov.NationalArchives.CaseLaw.Parse;

internal class OptimizedUKSCParser : OptimizedParser
{
    private static readonly ILogger logger = Logging.Factory.CreateLogger<OptimizedUKSCParser>();

    public static Judgment Parse(WordprocessingDocument doc, WordDocument preParsed, IOutsideMetadata meta,
        IEnumerable<AttachmentPair> attachments, TimeProvider timeProvider)
    {
        return new OptimizedUKSCParser(doc, preParsed, meta, attachments, timeProvider)
            .ProtectedParse(JudgmentType.Judgment);
    }

    private OptimizedUKSCParser(WordprocessingDocument doc, WordDocument preParsed, IOutsideMetadata meta,
        IEnumerable<AttachmentPair> attachments, TimeProvider timeProvider)
        : base(doc, preParsed, meta, attachments, timeProvider) { }

    /* second page break or first page break if first break is followed by a 'speech' */
    protected override List<IBlock> Header()
    {
        var header = new List<IBlock>();
        var firstPageBreakFound = false;
        while (i < PreParsed.Body.Count)
        {
            logger.LogTrace("parsing element " + i);
            var b = PreParsed.Body.ElementAt(i);
            if (firstPageBreakFound && b.LineBreakBefore)
            {
                return header;
            }

            if (b.LineBreakBefore && IsTitledJudgeName(b.Block))
            {
                return header;
            }

            header.Add(b.Block);
            i += 1;
            if (b.LineBreakBefore)
            {
                firstPageBreakFound = true;
            }
        }

        return null;
    }

    private readonly List<Enricher> headerEnrichers =
    [
        new RestrictionsEnricher(),
        new CrestSplitter(),
        new CiteEnricher(),
        new OnAppealFromRefEnricher(new CaseLawRef(new Citations())),
        new DateEnricher(),
        new PartyEnricher(),
        new LocationEnricher(),
        new JudgeEnricher()
    ];

    protected override IEnumerable<IBlock> EnrichHeader(IEnumerable<IBlock> header)
    {
        return Enricher.Enrich(header, headerEnrichers);
    }

    /* body */

    protected override List<IDecision> Body()
    {
        var opinions = Decisions();
        if (opinions is null)
        {
            opinions = new List<IDecision>(1);
        }

        var remainder = ParagraphsUntilEndOfBody();
        if (remainder.Count > 0)
        {
            IDecision dummy = new Decision { Contents = remainder };
            opinions.Add(dummy);
        }

        return opinions;
    }

    protected override bool IsTitledJudgeName(IBlock b)
    {
        if (b is not WLine line)
        {
            return false;
        }

        if (line.Style == "NewSpeech")
        {
            return true;
        }

        var text = line.NormalizedContent;
        if (text.Split().Length > 3)
        {
            return false;
        }

        if (text.StartsWith("LORD ", StringComparison.InvariantCultureIgnoreCase))
        {
            return true;
        }

        if (text.StartsWith("LADY ", StringComparison.InvariantCultureIgnoreCase))
        {
            return true;
        }

        return false;
    }

    protected override bool IsFirstLineOfCrossHeading(IBlock b)
    {
        if (b is not WLine line)
        {
            return false;
        }

        // if (line.Style is null)
        //     return false;
        if (line.Style == "Paraheading 2")
        {
            return true;
        }

        return false;
    }

    protected override bool IsWrapUp(WLine line)
    {
        if (line.Style != "ParaNoNumber")
        {
            return false;
        }

        if (i == PreParsed.Body.Count - 1)
        {
            return true;
        }

        var nextBlock = PreParsed.Body.ElementAt(i + 1).Block;
        if (nextBlock is not WLine nextLine)
        {
            return false;
        }

        if (nextLine.Style == "Quote")
        {
            return false;
        }

        if (nextLine is not WOldNumberedParagraph)
        {
            return false;
        }

        return true;
    }
}
