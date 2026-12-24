using System.Globalization;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat;
using SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Templates;
using SufiChain.SufiPlatform.SufiCom.Templates.AI;
using SufiChain.SufiPlatform.SufiCom.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Application.Templates.AI;

[Authorize(SufiComPermissions.Admin.Templates.Default)]
public class MessageTemplateEditorAiAppService : SufiApplicationService, IMessageTemplateEditorAiAppService
{
    private static readonly Regex FencedCodePattern = new(
        "```(?:html|scriban|txt|text)?\\s*([\\s\\S]*?)```",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IHooshvareCatalogAppService? _hooshvareCatalogAppService;
    private readonly IHooshvareRuntimeAppService? _hooshvareRuntimeAppService;
    private readonly IChatIntegrationService _chatIntegrationService;
    private readonly IStringLocalizerFactory _stringLocalizerFactory;

    public MessageTemplateEditorAiAppService(
        IHooshvareCatalogAppService hooshvareCatalogAppService,
        IHooshvareRuntimeAppService hooshvareRuntimeAppService,
        IChatIntegrationService chatIntegrationService,
        IStringLocalizerFactory stringLocalizerFactory)
    {
        _hooshvareCatalogAppService = hooshvareCatalogAppService;
        _hooshvareRuntimeAppService = hooshvareRuntimeAppService;
        _chatIntegrationService = chatIntegrationService;
        _stringLocalizerFactory = stringLocalizerFactory;
        LocalizationResource = typeof(SufiComResource);
    }

    public MessageTemplateEditorAiAppService(
        IChatIntegrationService chatIntegrationService,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceProvider serviceProvider)
    {
        _chatIntegrationService = chatIntegrationService;
        _stringLocalizerFactory = stringLocalizerFactory;
        _hooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();
        _hooshvareRuntimeAppService = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        LocalizationResource = typeof(SufiComResource);
    }

    public virtual async Task<bool> IsAvailableAsync()
    {
        if (!await AuthorizationService.IsGrantedAsync(SufiComPermissions.Admin.Templates.UseAiHooshvare))
        {
            return false;
        }

        return await TryGetHooshvareAsync() != null;
    }

    public virtual async Task<TemplateEditorAiWorkspaceStateDto> GetHooshvareWorkspaceAsync()
    {
        var hooshvare = await TryGetHooshvareAsync();
        return new TemplateEditorAiWorkspaceStateDto
        {
            WorkspaceName = hooshvare?.WorkspaceName,
            IsConfigured = hooshvare != null && hooshvare.WorkspaceId != Guid.Empty
        };
    }

    public virtual async Task<TemplateEditorAiHooshvareStateDto> GetHooshvareStateAsync()
    {
        var hooshvare = await TryGetHooshvareAsync();
        return new TemplateEditorAiHooshvareStateDto
        {
            HooshvareId = hooshvare?.Id,
            WorkspaceId = hooshvare != null && hooshvare.WorkspaceId != Guid.Empty
                ? hooshvare.WorkspaceId
                : null,
            DisplayName = hooshvare?.DisplayName ?? "Message Template Editor",
            WorkspaceName = hooshvare?.WorkspaceName,
            IsConfigured = hooshvare != null && hooshvare.WorkspaceId != Guid.Empty,
            IsAvailable = hooshvare != null,
            PersistChatSession = hooshvare?.PersistChatSession ?? false,
            AllowUserModelSelection = hooshvare?.AllowUserModelSelection ?? false,
            AllowComposerEmoji = hooshvare?.AllowComposerEmoji ?? true,
            AllowComposerAudio = hooshvare?.AllowComposerAudio ?? false,
            AllowComposerAttachment = hooshvare?.AllowComposerAttachment ?? false,
            AllowComposerContext = hooshvare?.AllowComposerContext ?? false,
            PromptVersion = hooshvare?.PromptVersion ?? 0,
            ShortcutPrompts = ParseShortcutPrompts(hooshvare?.ShortcutPromptsJson)
        };
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async Task<List<ChatSessionListDto>> GetSessionsAsync(TemplateEditorAiSessionListInput input)
    {
        Check.NotNull(input, nameof(input));
        var hooshvare = await GetRequiredHooshvareAsync();
        var sessions = await _chatIntegrationService.GetMySessionsAsync(new GetMyChatSessionsInput
        {
            ConversationKind = ConversationKind.Assistant,
            MaxResultCount = Math.Max(1, input.MaxResultCount),
            SkipCount = 0,
            Sorting = nameof(ChatSessionListDto.LastMessageTime) + " DESC"
        });

        var filtered = sessions.Items
            .Where(session => SessionMatchesTemplate(session, hooshvare.Id, input.TemplateKey, input.Culture, input.Channel))
            .ToList();

        if (filtered.Count > 0)
        {
            return filtered;
        }

        var created = await CreateTemplateHooshvareSessionAsync(hooshvare, input.TemplateKey, input.Culture, input.Channel);
        var listItem = new ChatSessionListDto
        {
            Id = created.Id,
            Title = created.Title,
            AccessMode = created.AccessMode,
            ConversationKind = created.ConversationKind,
            ChannelOrigin = created.ChannelOrigin,
            Status = created.Status,
            AssistantWorkspaceId = created.AssistantWorkspaceId,
            AssistantWorkspaceName = created.AssistantWorkspaceName,
            AssistantId = created.AssistantId,
            IsExternallyOrchestrated = created.IsExternallyOrchestrated,
            LastMessageTime = created.LastMessageTime,
            ParticipantCount = created.Participants.Count
        };
        foreach (var extraProperty in created.ExtraProperties)
        {
            listItem.ExtraProperties[extraProperty.Key] = extraProperty.Value;
        }

        return [listItem];
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual Task<ChatSessionDto> GetSessionAsync(Guid sessionId)
    {
        return _chatIntegrationService.GetSessionAsync(sessionId);
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async Task<ChatSessionDto> CreateSessionAsync(TemplateEditorAiSessionListInput input)
    {
        Check.NotNull(input, nameof(input));
        var hooshvare = await GetRequiredHooshvareAsync();
        return await CreateTemplateHooshvareSessionAsync(hooshvare, input.TemplateKey, input.Culture, input.Channel);
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async Task<List<ChatMessageDto>> GetMessagesAsync(Guid sessionId)
    {
        var messages = await _chatIntegrationService.GetMessagesAsync(new GetChatMessageListInput
        {
            SessionId = sessionId,
            IncludeInternal = false,
            MaxResultCount = 200,
            SkipCount = 0,
            Sorting = nameof(ChatMessageDto.CreationTime)
        });

        return messages.Items.ToList();
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async Task<TemplateEditorAiAssistResultDto> AssistAsync(TemplateEditorAiAssistInput input)
    {
        Check.NotNull(input, nameof(input));
        var hooshvare = await GetRequiredHooshvareAsync();
        var response = await RequireRuntime().SendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = hooshvare.Id,
            Message = BuildUserPrompt(input),
            PersistChatSession = false,
            MetadataJson = BuildHooshvareContext(input)
        });

        return MapResult(input.Content, response.Message, response.WorkspaceName, response.TotalTokens);
    }

    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async Task<TemplateEditorAiAssistResultDto> SendMessageAsync(TemplateEditorAiChatRequestDto input)
    {
        Check.NotNull(input, nameof(input));
        var hooshvare = await GetRequiredHooshvareAsync();
        var metadataJson = HooshvareRequestContextMetadata.Merge(
            BuildSessionMetadata(hooshvare.WorkspaceId, hooshvare.Id, input.TemplateKey, input.Culture, input.Channel),
            BuildHooshvareContextValues(input));
        var history = input.ConversationHistory;

        var response = await RequireRuntime().SendAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = hooshvare.Id,
            SessionId = input.SessionId,
            Message = BuildUserPrompt(input),
            PersistChatSession = false,
            ConversationHistory = history,
            MetadataJson = metadataJson,
            ModelConfigurationId = input.ModelConfigurationId,
            ReasoningEffort = input.ReasoningEffort
        });

        return MapResult(
            input.Content,
            response.Message,
            response.WorkspaceName,
            response.TotalTokens,
            response.SessionId,
            response.PersistedChatSession,
            response.PromptVersion,
            response.Model);
    }

#if !NETSTANDARD2_0
    [Authorize(SufiComPermissions.Admin.Templates.UseAiHooshvare)]
    public virtual async IAsyncEnumerable<TemplateEditorAiAssistResultDto> StreamAssistAsync(
        TemplateEditorAiAssistInput input)
    {
        Check.NotNull(input, nameof(input));
        var hooshvare = await GetRequiredHooshvareAsync();
        var contentBuilder = new StringBuilder();

        await foreach (var chunk in RequireRuntime().StreamAsync(new HooshvareRuntimeRequestDto
        {
            HooshvareId = hooshvare.Id,
            Message = BuildUserPrompt(input),
            PersistChatSession = false,
            MetadataJson = BuildHooshvareContext(input)
        }))
        {
            if (!string.IsNullOrEmpty(chunk.Message))
            {
                contentBuilder.Clear();
                contentBuilder.Append(chunk.Message);
            }

            yield return MapResult(
                input.Content,
                contentBuilder.ToString(),
                chunk.WorkspaceName,
                chunk.TotalTokens);
        }
    }
#endif

    private IHooshvareRuntimeAppService RequireRuntime() =>
        _hooshvareRuntimeAppService
        ?? throw new BusinessException("AIHooshvare:HooshvareNotFound");

    protected virtual async Task<HooshvareCatalogItemDto?> TryGetHooshvareAsync()
    {
        if (_hooshvareCatalogAppService == null)
        {
            return null;
        }

        try
        {
            return await _hooshvareCatalogAppService.GetByKeyAsync(SufiComTemplateEditorHooshvareKeys.Key);
        }
        catch (BusinessException ex) when (ex.Code == "AIHooshvare:HooshvareNotFound" ||
                                           ex.Code == "AIHooshvare:HooshvareDisabled")
        {
            return null;
        }
    }

    protected virtual async Task<HooshvareCatalogItemDto> GetRequiredHooshvareAsync()
    {
        return await TryGetHooshvareAsync()
               ?? throw new BusinessException("AIHooshvare:HooshvareNotFound");
    }

    protected virtual string BuildUserPrompt(TemplateEditorAiAssistInput input)
    {
        var variables = input.Variables.Count == 0
            ? string.Empty
            : "\nVariables:\n" + string.Join("\n", input.Variables.Select(v => $"- {v.Key}: {v.Description}"));
        var htmlDirectionRule = input.Channel == MessageChannel.Email
            ? "\nRule: HTML templates use an LTR document shell. Add dir=\"rtl\" on inner elements for RTL text only."
            : string.Empty;

        return $"""
            Action: {input.Action}
            Template key: {input.TemplateKey}
            Culture: {input.Culture}
            Channel: {input.Channel}
            Subject: {input.Subject}
            Description: {input.Description}
            User prompt: {input.Prompt}
            {htmlDirectionRule}
            {variables}

            Current template content:
            ```
            {input.Content}
            ```
            """;
    }

    protected virtual string BuildHooshvareContext(TemplateEditorAiAssistInput input)
    {
        return HooshvareRequestContextMetadata.BuildJson(BuildHooshvareContextValues(input));
    }

    protected virtual IReadOnlyDictionary<string, string> BuildHooshvareContextValues(TemplateEditorAiAssistInput input)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["channel"] = input.Channel.ToString(),
            ["culture"] = input.Culture,
            ["subject"] = string.IsNullOrWhiteSpace(input.Subject) ? "(none)" : input.Subject,
            ["body"] = string.IsNullOrWhiteSpace(input.Content) ? "(empty)" : input.Content,
            ["placeholders"] = JsonSerializer.Serialize(input.Variables)
        };
    }

    protected virtual TemplateEditorAiAssistResultDto MapResult(
        string originalContent,
        string assistantMessage,
        string workspaceName,
        int? totalTokens,
        Guid? sessionId = null,
        bool persistedChatSession = false,
        int promptVersion = 0,
        string? model = null)
    {
        var suggested = ExtractSuggestedContent(assistantMessage) ?? assistantMessage.Trim();
        return new TemplateEditorAiAssistResultDto
        {
            SessionId = sessionId,
            PersistedChatSession = persistedChatSession,
            AssistantMessage = assistantMessage,
            OriginalContent = originalContent,
            SuggestedContent = suggested,
            RequiresDiffReview = !string.Equals(originalContent, suggested, StringComparison.Ordinal),
            WorkspaceName = workspaceName,
            TotalTokens = totalTokens,
            PromptVersion = promptVersion,
            Model = model
        };
    }

    protected virtual List<string> ParseShortcutPrompts(string? shortcutPromptsJson)
    {
        var resolved = HooshvareShortcutPromptsDocument.Resolve(
            shortcutPromptsJson,
            CultureInfo.CurrentUICulture.Name,
            _stringLocalizerFactory);
        if (resolved.Count > 0)
        {
            return resolved.ToList();
        }

        return ["Rewrite", "Translate", "ImproveHtml", "GenerateFromPrompt"];
    }

    protected virtual string BuildSessionMetadata(
        Guid workspaceId,
        Guid assistantId,
        string templateKey,
        string culture,
        MessageChannel channel)
    {
        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["assistant.workspaceId"] = workspaceId,
            ["assistant.id"] = assistantId,
            ["templateEditor.templateKey"] = templateKey,
            ["templateEditor.culture"] = culture,
            ["templateEditor.channel"] = channel.ToString()
        });
    }

    protected virtual bool SessionMatchesTemplate(
        ChatSessionListDto session,
        Guid assistantId,
        string templateKey,
        string culture,
        MessageChannel channel)
    {
        return session.AssistantId == assistantId
               && MatchesProperty(session.ExtraProperties, "templateEditor.templateKey", templateKey)
               && MatchesProperty(session.ExtraProperties, "templateEditor.culture", culture)
               && MatchesProperty(session.ExtraProperties, "templateEditor.channel", channel.ToString());
    }

    protected static bool MatchesProperty(
        IReadOnlyDictionary<string, object?> extraProperties,
        string key,
        string expected)
    {
        return extraProperties.TryGetValue(key, out var value)
               && string.Equals(value?.ToString(), expected, StringComparison.OrdinalIgnoreCase);
    }

    protected virtual async Task<ChatSessionDto> CreateTemplateHooshvareSessionAsync(
        HooshvareCatalogItemDto hooshvare,
        string templateKey,
        string culture,
        MessageChannel channel)
    {
        return await _chatIntegrationService.CreateSessionAsync(new CreateChatSessionInput
        {
            Title = $"{hooshvare.DisplayName} · {templateKey}",
            AccessMode = AccessMode.Internal,
            ConversationKind = ConversationKind.Assistant,
            ChannelOrigin = ChannelOrigin.Admin,
            AssistantWorkspaceId = hooshvare.WorkspaceId,
            AssistantId = hooshvare.Id,
            ExternalOrchestration = true,
            Origin = ChatSessionOrigin.Contextual,
            ExtraProperties =
            {
                ["templateEditor.templateKey"] = templateKey,
                ["templateEditor.culture"] = culture,
                ["templateEditor.channel"] = channel.ToString()
            },
            Participants = CurrentUser.Id.HasValue
                ? new List<AddChatParticipantInput>
                {
                    new()
                    {
                        UserId = CurrentUser.Id,
                        ParticipantKind = ChatMessageSenderKind.Operator,
                        DisplayName = CurrentUser.UserName
                    }
                }
                : new List<AddChatParticipantInput>()
        });
    }

    protected virtual string? ExtractSuggestedContent(string assistantMessage)
    {
        var match = FencedCodePattern.Match(assistantMessage);
        if (match.Success)
        {
            return match.Groups[1].Value.Trim();
        }

        return null;
    }
}
