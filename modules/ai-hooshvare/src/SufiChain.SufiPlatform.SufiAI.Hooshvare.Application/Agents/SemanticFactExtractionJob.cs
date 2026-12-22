using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class SemanticFactExtractionJobArgs
{
    public Guid? TenantId { get; set; }

    public string WorkspaceName { get; set; } = string.Empty;

    public string SubjectKind { get; set; } = AgentMemorySubject.UserKind;

    public string SubjectId { get; set; } = string.Empty;

    public string Transcript { get; set; } = string.Empty;

    public string Provenance { get; set; } = string.Empty;
}

/// <summary>
/// Extracts semantic facts after a conversation. Runs only while the Agents feature is on.
/// An empty model setting uses the workspace chat model.
/// </summary>
public class SemanticFactExtractionJob : AsyncBackgroundJob<SemanticFactExtractionJobArgs>, ITransientDependency
{
    public const string Prompt =
        "Extract durable facts about the user from the conversation. Reply with JSON only: {\"facts\":[{\"key\":\"\",\"value\":\"\",\"confidence\":0.0}]}. Do not write fact: lines. Omit guesses.";

    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IFeatureChecker _features;
    private readonly ISettingProvider _settings;
    private readonly ISufiAIChatService _chat;
    private readonly AgentMemoryWriter _writer;
    private readonly ILogger<SemanticFactExtractionJob> _logger;

    public SemanticFactExtractionJob(
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IFeatureChecker features,
        ISettingProvider settings,
        ISufiAIChatService chat,
        AgentMemoryWriter writer,
        ILogger<SemanticFactExtractionJob> logger)
    {
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _features = features;
        _settings = settings;
        _chat = chat;
        _writer = writer;
        _logger = logger;
    }

    public override async Task ExecuteAsync(SemanticFactExtractionJobArgs args)
    {
        using (_currentTenant.Change(args.TenantId))
        {
            if (!SemanticFactExtraction.ScopeMatches(args.TenantId, _currentTenant.Id))
            {
                return;
            }

            if (!await _features.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(args.WorkspaceName) || string.IsNullOrWhiteSpace(args.Transcript))
            {
                return;
            }

            var modelId = await ReadModelAsync();
            SufiAIChatResponse response;
            try
            {
                response = await _chat.CompleteAsync(new SufiAIChatRequest
                {
                    WorkspaceName = args.WorkspaceName,
                    ModelConfigurationId = modelId,
                    Temperature = 0,
                    SystemPrompt = Prompt,
                    Messages = new List<SufiAIChatMessage>
                    {
                        new()
                        {
                            Role = SufiAIChatRoles.User,
                            Content = args.Transcript
                        }
                    }
                });
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Semantic fact extraction did not complete for tenant {TenantId}.", args.TenantId);
                return;
            }

            var facts = SemanticFactExtraction.ForTenant(args.TenantId, SemanticFactExtraction.Parse(response.Content));
            if (facts.Count == 0)
            {
                return;
            }

            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await _writer.WriteFactsAsync(
                args.TenantId,
                new AgentMemorySubject(args.SubjectKind, args.SubjectId),
                facts,
                args.Provenance);
            await uow.CompleteAsync();
        }
    }

    private async Task<Guid?> ReadModelAsync()
    {
        var raw = await _settings.GetOrNullAsync(AIHooshvareSettings.FactExtractionModelConfigurationId);
        return Guid.TryParse(raw, out var modelId) && modelId != Guid.Empty ? modelId : null;
    }
}
