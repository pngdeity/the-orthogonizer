using System.Text.Json;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Middleware;
using TheOrthogonizer.Models;
using TheOrthogonizer.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TheOrthogonizer;

public sealed class ReviewerOrchestrator
{
    private readonly ReviewerConfig _config;
    private readonly IDocumentParser _documentParser;
    private readonly ISectionSegmenter _sectionSegmenter;
    private readonly IAnnotationEngine _annotationEngine;
    private readonly IStyleGuidelineRepository _styleGuidelineRepo;
    private readonly IReferenceValidator _referenceValidator;
    private readonly IChatClient _chatClient;
    private readonly IPiiRedactor? _piiRedactor;
    private readonly IHumanReviewCallback? _humanReviewCallback;
    private readonly JournalStyleConfig _journalConfig;
    private readonly JsonSerializerOptions _jsonOptions;

    public ReviewerOrchestrator(
        ReviewerConfig config,
        IDocumentParser documentParser,
        ISectionSegmenter sectionSegmenter,
        IAnnotationEngine annotationEngine,
        IStyleGuidelineRepository styleGuidelineRepo,
        IReferenceValidator referenceValidator,
        IChatClient chatClient,
        JournalStyleConfig journalConfig,
        IPiiRedactor? piiRedactor = null,
        IHumanReviewCallback? humanReviewCallback = null)
    {
        _config = config;
        _documentParser = documentParser;
        _sectionSegmenter = sectionSegmenter;
        _annotationEngine = annotationEngine;
        _styleGuidelineRepo = styleGuidelineRepo;
        _referenceValidator = referenceValidator;
        _chatClient = chatClient;
        _journalConfig = journalConfig;
        _piiRedactor = piiRedactor;
        _humanReviewCallback = humanReviewCallback;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<AnnotatedDocument> ReviewAsync(
        DocumentInput input,
        CancellationToken ct = default)
    {
        var doc = _documentParser.Parse(input.Content, input.DocumentId);

        var sections = _sectionSegmenter.ExtractSections(doc);
        var batches = _sectionSegmenter.CreateBatches(
            sections, _config.MaxTokensPerLlmBatch);

        var styleTask = RunStyleReviewAsync(batches, ct);
        var techTask = RunTechnicalReviewAsync(batches, ct);
        var refTask = RunReferenceReviewAsync(doc, ct);

        await Task.WhenAll(styleTask, techTask, refTask);

        var synthesisInput = new SynthesisInput
        {
            StyleFindings = styleTask.Result,
            TechnicalFindings = techTask.Result,
            ReferenceFindings = refTask.Result
        };

        FeedbackPlan plan;
        if (synthesisInput.StyleFindings.Count == 0
            && synthesisInput.TechnicalFindings.Count == 0
            && synthesisInput.ReferenceFindings.Count == 0)
        {
            plan = new FeedbackPlan
            {
                DocumentId = doc.DocumentId,
                Findings = [],
                Summary = new FeedbackSummary { ExecutiveSummary = "No findings produced." }
            };
        }
        else
        {
            plan = await RunSynthesisAsync(synthesisInput, ct);
        }
        var approvedPlan = await RunHumanGateAsync(plan, ct);
        var result = await _annotationEngine.ApplyAnnotationsAsync(doc, approvedPlan, ct);

        return result;
    }

    private async Task<List<StyleReviewFinding>> RunStyleReviewAsync(
        List<SectionBatch> batches, CancellationToken ct)
    {
        var agent = BuildStyleAgent();
        var session = await agent.CreateSessionAsync(ct);

        var allFindings = new List<StyleReviewFinding>();
        foreach (var batch in batches)
        {
            var userMessage = Prompts.StyleReviewerPrompts.FormatBatch(
                batch, _journalConfig);
            var response = await agent.RunAsync(userMessage, session,
                cancellationToken: ct);
            var findings = JsonSerializer.Deserialize<List<StyleReviewFinding>>(
                response.Text, _jsonOptions)
                ?? throw new InvalidOperationException(
                    "StyleReviewer returned invalid JSON");
            allFindings.AddRange(findings);
        }
        return allFindings;
    }

    private async Task<List<TechnicalReviewFinding>> RunTechnicalReviewAsync(
        List<SectionBatch> batches, CancellationToken ct)
    {
        var agent = BuildTechnicalAgent();
        var session = await agent.CreateSessionAsync(ct);

        var allFindings = new List<TechnicalReviewFinding>();
        foreach (var batch in batches)
        {
            var userMessage = Prompts.TechnicalReviewerPrompts.FormatBatch(batch);
            var response = await agent.RunAsync(userMessage, session,
                cancellationToken: ct);
            var findings = JsonSerializer.Deserialize<List<TechnicalReviewFinding>>(
                response.Text, _jsonOptions)
                ?? throw new InvalidOperationException(
                    "TechnicalReviewer returned invalid JSON");
            allFindings.AddRange(findings);
        }
        return allFindings;
    }

    private async Task<List<ReferenceReviewFinding>> RunReferenceReviewAsync(
        AcademicDocument doc, CancellationToken ct)
    {
        var citations = doc.Citations;
        if (citations.Count == 0)
            return [];

        var agent = BuildReferenceAgent();
        var session = await agent.CreateSessionAsync(ct);

        var citationBatches = CreateCitationBatches(
            citations, _config.MaxTokensPerLlmBatch);

        var allFindings = new List<ReferenceReviewFinding>();
        foreach (var batch in citationBatches)
        {
            var userMessage = Prompts.ReferenceReviewerPrompts.FormatBatch(
                batch.Citations, batch.BatchIndex, batch.TotalBatches);
            var response = await agent.RunAsync(userMessage, session,
                cancellationToken: ct);
            var findings = JsonSerializer.Deserialize<List<ReferenceReviewFinding>>(
                response.Text, _jsonOptions)
                ?? throw new InvalidOperationException(
                    "ReferenceReviewer returned invalid JSON");
            allFindings.AddRange(findings);
        }
        return allFindings;
    }

    private async Task<FeedbackPlan> RunSynthesisAsync(
        SynthesisInput input, CancellationToken ct)
    {
        var agent = BuildSynthesisAgent();
        var session = await agent.CreateSessionAsync(ct);

        var userMessage = Prompts.SynthesisPrompts.Format(
            input.StyleFindings,
            input.TechnicalFindings,
            input.ReferenceFindings);

        var response = await agent.RunAsync(userMessage, session,
            cancellationToken: ct);
        return JsonSerializer.Deserialize<FeedbackPlan>(
            response.Text, _jsonOptions)
            ?? throw new InvalidOperationException(
                "SynthesisAgent returned invalid JSON");
    }

    private async Task<FeedbackPlan> RunHumanGateAsync(FeedbackPlan plan, CancellationToken ct)
    {
        var threshold = _config.AutoApproveBelowSeverity;
        foreach (var f in plan.Findings)
        {
            if (f.Severity.IsBelow(threshold))
                f.IsApproved = true;
        }

        var requiresReview = plan.Findings
            .Where(f => f.Severity.IsAtLeast(threshold))
            .ToList();

        if (requiresReview.Count == 0)
            return plan;

        if (_humanReviewCallback == null)
        {
            foreach (var f in requiresReview)
                f.IsApproved = true;
            return plan;
        }

        var shouldReview = await _humanReviewCallback.BeginReviewAsync(plan, ct);
        if (!shouldReview)
        {
            foreach (var f in requiresReview)
                f.IsApproved = true;
            return plan;
        }

        var rewriteRequested = new List<FeedbackItem>();
        try
        {
            foreach (var f in requiresReview)
            {
                var decision = await _humanReviewCallback.OnReviewFindingAsync(f, ct);
                switch (decision)
                {
                    case HumanReviewDecision.Approve:
                        f.IsApproved = true;
                        break;
                    case HumanReviewDecision.Reject:
                        f.IsApproved = false;
                        break;
                    case HumanReviewDecision.Skip:
                        break;
                    case HumanReviewDecision.RequestRewrite:
                        f.IsApproved = false;
                        Console.WriteLine(
                            $"RequestRewrite received for {f.FeedbackId} — " +
                            $"finding marked for retry");
                        rewriteRequested.Add(f);
                        break;
                }
            }
        }
        finally
        {
            await _humanReviewCallback.EndReviewAsync(plan, ct);
        }

        if (rewriteRequested.Count > 0)
        {
            Console.WriteLine(
                $"{rewriteRequested.Count} findings with RequestRewrite " +
                $"— queued for future retry");
        }

        return plan;
    }

    private static List<CitationBatch> CreateCitationBatches(
        List<CitationRef> citations, int maxTokensPerBatch)
    {
        var batches = new List<CitationBatch>();
        var currentBatch = new List<CitationRef>();
        var currentTokens = 0;
        var batchIndex = 0;

        foreach (var c in citations)
        {
            var tokens = c.RawText.Length / 4;
            if (currentTokens + tokens > maxTokensPerBatch && currentBatch.Count > 0)
            {
                batches.Add(new CitationBatch
                {
                    BatchId = Guid.NewGuid().ToString(),
                    DocumentId = "doc",
                    Citations = [..currentBatch],
                    BatchIndex = batchIndex++,
                    TotalBatches = 0
                });
                currentBatch = [];
                currentTokens = 0;
            }
            currentBatch.Add(c);
            currentTokens += tokens;
        }

        if (currentBatch.Count > 0)
        {
            batches.Add(new CitationBatch
            {
                BatchId = Guid.NewGuid().ToString(),
                DocumentId = "doc",
                Citations = [..currentBatch],
                BatchIndex = batchIndex,
                TotalBatches = 0
            });
        }

        var total = batches.Count;
        for (int i = 0; i < batches.Count; i++)
            batches[i] = batches[i] with { TotalBatches = total };

        return batches;
    }

    private ChatClientAgent BuildStyleAgent()
    {
        var tools = new List<AITool>
        {
            StyleGuidelineSearchTool.CreateSearchFunction(_styleGuidelineRepo),
            StyleGuidelineSearchTool.CreateGetEntryFunction(_styleGuidelineRepo),
        };

        return ApplyPiiMiddleware(new ChatClientAgent(
            _chatClient,
            instructions: Prompts.StyleReviewerPrompts.SystemPrompt,
            name: "StyleReviewer",
            description: "Reviews paper sections against journal style guidelines.",
            tools: tools));
    }

    private ChatClientAgent BuildTechnicalAgent()
    {
        return ApplyPiiMiddleware(new ChatClientAgent(
            _chatClient,
            instructions: Prompts.TechnicalReviewerPrompts.SystemPrompt(
                _journalConfig.JournalId),
            name: "TechnicalReviewer",
            description: "Reviews paper sections for technical quality."));
    }

    private ChatClientAgent BuildReferenceAgent()
    {
        var tools = new List<AITool>
        {
            ReferenceValidationTool.CreateFunction(
                _referenceValidator, _journalConfig.CitationFormat),
        };

        return ApplyPiiMiddleware(new ChatClientAgent(
            _chatClient,
            instructions: Prompts.ReferenceReviewerPrompts.SystemPrompt(
                _journalConfig.CitationFormat),
            name: "ReferenceReviewer",
            description: "Reviews references for accuracy and format.",
            tools: tools));
    }

    private ChatClientAgent BuildSynthesisAgent()
    {
        var tools = new List<AITool>
        {
            ConflictDetectionTool.CreateDetectConflictsFunction(),
            ConflictDetectionTool.CreateResolveFunction(),
        };

        return ApplyPiiMiddleware(new ChatClientAgent(
            _chatClient,
            instructions: Prompts.SynthesisPrompts.SystemPrompt,
            name: "SynthesisAgent",
            description: "Synthesizes review findings into a FeedbackPlan.",
            tools: tools));
    }

    private ChatClientAgent ApplyPiiMiddleware(ChatClientAgent agent)
    {
        if (_config.EnablePiiRedaction && _piiRedactor != null)
            return (ChatClientAgent)agent.UsePiiRedaction(_piiRedactor);

        return agent;
    }
}

public sealed record CitationBatch
{
    public required string BatchId { get; init; }
    public required string DocumentId { get; init; }
    public required List<CitationRef> Citations { get; init; }
    public int BatchIndex { get; init; }
    public int TotalBatches { get; init; }
}
