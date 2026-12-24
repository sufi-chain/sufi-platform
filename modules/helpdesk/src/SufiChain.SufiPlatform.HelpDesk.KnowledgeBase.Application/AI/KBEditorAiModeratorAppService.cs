using System.Text.Json;

using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiCom.Chat;

using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;

using SufiChain.SufiPlatform.SufiCom.Chat.Integration;

using SufiChain.SufiPlatform.SufiCom.Chat.Messages;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.HelpDesk;

using SufiChain.SufiPlatform.HelpDesk.Projects;

using SufiChain.SufiPlatform.HelpDesk.Ai;

using SufiChain.SufiPlatform.HelpDesk.Features;

using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Permissions;

using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.Application.Dtos;

using SufiChain.SufiPlatform.Application.Services;

using Volo.Abp;

using Volo.Abp.Features;

using Volo.Abp.Uow;

using SufiChain.SufiPlatform.SufiCom;

using SufiChain.SufiPlatform.Data;

using Volo.Abp.Data;





namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;



[RequiresFeature(HelpDeskFeatures.Names.KnowledgeBase)]

[Authorize(KnowledgeBasePermissions.Articles.AiModerator)]

public class KBEditorAiModeratorAppService : SufiApplicationService, IKBEditorAiModeratorAppService

{

    public const string Purpose = "ContentEditing";

    public const string LinkedEntityType = "KBArticle";

    public const string LinkRole = "PrimaryAssistant";



    private const string SessionProjectIdKey = "helpdesk.kb.projectId";

    private const string SessionPurposeKey = "helpdesk.kb.purpose";

    private const string SessionHooshvareNameKey = "helpdesk.kb.hooshvareName";

    private const string MessageProposalKey = "helpdesk.kb.proposal";



    private readonly IKBArticleRepository _articleRepository;

    private readonly IHelpDeskAiWorkspaceResolver _workspaceResolver;

    private readonly IHooshvareRuntimeAppService? _hooshvareRuntimeAppService;

    private readonly IChatIntegrationService _chatIntegrationService;

    private readonly IConversationLinkAppService _conversationLinkAppService;

    private readonly ISufiAIAudioService? _audioService;

    private readonly IHelpDeskAiWorkspaceRuntimeResolver _workspaceRuntimeResolver;

    private readonly IKbArticleEditorHooshvareResolver _articleEditorHooshvareResolver;



    public KBEditorAiModeratorAppService(

        IKBArticleRepository articleRepository,

        IHelpDeskAiWorkspaceResolver workspaceResolver,

        IHooshvareRuntimeAppService hooshvareRuntimeAppService,

        IChatIntegrationService chatIntegrationService,

        IConversationLinkAppService conversationLinkAppService,

        ISufiAIAudioService audioService,

        IHelpDeskAiWorkspaceRuntimeResolver workspaceRuntimeResolver,

        IKbArticleEditorHooshvareResolver articleEditorHooshvareResolver)

    {

        _articleRepository = articleRepository;

        _workspaceResolver = workspaceResolver;

        _hooshvareRuntimeAppService = hooshvareRuntimeAppService;

        _chatIntegrationService = chatIntegrationService;

        _conversationLinkAppService = conversationLinkAppService;

        _audioService = audioService;

        _workspaceRuntimeResolver = workspaceRuntimeResolver;

        _articleEditorHooshvareResolver = articleEditorHooshvareResolver;

    }

    public KBEditorAiModeratorAppService(
        IKBArticleRepository articleRepository,
        IHelpDeskAiWorkspaceResolver workspaceResolver,
        IChatIntegrationService chatIntegrationService,
        IConversationLinkAppService conversationLinkAppService,
        IHelpDeskAiWorkspaceRuntimeResolver workspaceRuntimeResolver,
        IKbArticleEditorHooshvareResolver articleEditorHooshvareResolver,
        IServiceProvider serviceProvider)
    {
        _articleRepository = articleRepository;
        _workspaceResolver = workspaceResolver;
        _chatIntegrationService = chatIntegrationService;
        _conversationLinkAppService = conversationLinkAppService;
        _workspaceRuntimeResolver = workspaceRuntimeResolver;
        _articleEditorHooshvareResolver = articleEditorHooshvareResolver;
        _hooshvareRuntimeAppService = serviceProvider.GetService<IHooshvareRuntimeAppService>();
        _audioService = serviceProvider.GetService<ISufiAIAudioService>();
    }



    public virtual async Task<EditorAiSessionDto?> FindAssistantSessionAsync(Guid articleId)

    {

        var article = await _articleRepository.GetAsync(articleId, includeDetails: true);

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);

        var binding = await ResolveEditorBindingAsync(article.ProjectId);

        var links = await _conversationLinkAppService.GetByEntityAsync(LinkedEntityType, articleId);

        var primaryLink = links.FirstOrDefault(x => string.Equals(x.LinkRole, LinkRole, StringComparison.OrdinalIgnoreCase))

            ?? links.FirstOrDefault();

        if (primaryLink == null)

        {

            return null;

        }



        var existingSession = await _chatIntegrationService.GetSessionAsync(primaryLink.SessionId);

        return await MapSessionAsync(existingSession, article.Id, article.ProjectId, ResolveSessionBinding(existingSession, article.ProjectId) ?? binding);

    }



    public virtual async Task<EditorAiSessionDto> GetOrCreateAssistantSessionAsync(Guid articleId)

    {

        var article = await _articleRepository.GetAsync(articleId, includeDetails: true);

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);

        var translation = article.GetPreferredTranslation();

        var binding = await ResolveEditorBindingAsync(article.ProjectId);



        var links = await _conversationLinkAppService.GetByEntityAsync(LinkedEntityType, articleId);

        var primaryLink = links.FirstOrDefault(x => string.Equals(x.LinkRole, LinkRole, StringComparison.OrdinalIgnoreCase))

            ?? links.FirstOrDefault();



        if (primaryLink != null)

        {

            var existingSession = await _chatIntegrationService.GetSessionAsync(primaryLink.SessionId);

            return await MapSessionAsync(existingSession, article.Id, article.ProjectId, ResolveSessionBinding(existingSession, article.ProjectId) ?? binding);

        }



        var session = await _chatIntegrationService.CreateSessionAsync(new CreateChatSessionInput

        {

            Title = translation.Title,

            AccessMode = AccessMode.Internal,

            ConversationKind = ConversationKind.Assistant,

            ChannelOrigin = ChannelOrigin.Admin,

            AssistantWorkspaceId = binding.WorkspaceId,

            AssistantId = binding.HooshvareId,

            ExternalOrchestration = true,

            Origin = ChatSessionOrigin.Contextual,

            ExtraProperties = BuildSessionExtraProperties(binding),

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



        await _conversationLinkAppService.CreateAsync(new CreateConversationLinkInput

        {

            SessionId = session.Id,

            LinkedEntityType = LinkedEntityType,

            LinkedEntityId = article.Id.ToString("D"),

            LinkRole = LinkRole,

            ExtraProperties =

            {

                ["helpdesk.kb.articleId"] = article.Id,

                ["helpdesk.kb.projectId"] = article.ProjectId,

                ["helpdesk.ai.workspaceId"] = binding.WorkspaceId,

                ["helpdesk.ai.hooshvareId"] = binding.HooshvareId,

                ["helpdesk.ai.hooshvareName"] = binding.HooshvareName,

                ["helpdesk.kb.purpose"] = Purpose

            }

        });



        return await MapSessionAsync(session, article.Id, article.ProjectId, binding);

    }



    public virtual async Task<PagedResultDto<EditorAiMessageDto>> GetMessagesAsync(GetEditorAiMessagesInput input)

    {

        var messages = await _chatIntegrationService.GetMessagesAsync(new GetChatMessageListInput

        {

            SessionId = input.SessionId,

            IncludeInternal = true,

            SkipCount = input.SkipCount,

            MaxResultCount = input.MaxResultCount,

            Sorting = input.Sorting

        });



        return new PagedResultDto<EditorAiMessageDto>(

            messages.TotalCount,

            messages.Items.Select(MapMessage).ToList());

    }



    [UnitOfWork(false)]

    public virtual async Task<EditorAiMessageDto> SendMessageAsync(SendEditorAiMessageInput input)

    {

        using var automatedCaller = SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services.KnowledgeBasePublicationAmbient.Begin(
            SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Services.KnowledgeBaseAutomatedCaller.AiModerator);

        var session = input.SessionId.HasValue

            ? await _chatIntegrationService.GetSessionAsync(input.SessionId.Value)

            : await GetOrCreateSessionEntityAsync(input.ArticleId);



        var article = await _articleRepository.GetAsync(input.ArticleId, includeDetails: true);

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);

        var translation = article.GetPreferredTranslation(input.LanguageCode);

        var definition = await _articleEditorHooshvareResolver.ResolveAsync(article.ProjectId);

        var binding = ResolveSessionBinding(session, article.ProjectId) ?? await ResolveEditorBindingAsync(article.ProjectId);

        binding.HooshvareId = definition.Id;



        await CommitOperatorTurnAsync(session.Id, input.Message);



        try

        {

            if (_hooshvareRuntimeAppService == null)
            {
                throw new BusinessException(KnowledgeBaseErrorCodes.AiWorkspaceNotConfigured);
            }

            var aiResponse = await _hooshvareRuntimeAppService.SendAsync(new HooshvareRuntimeRequestDto

            {

                HooshvareId = definition.Id,

                Message = BuildUserPrompt(input, article),

                ConversationHistory = await BuildConversationHistoryAsync(session.Id),

                SessionId = session.Id,

                PersistChatSession = false,

                MetadataJson = BuildHooshvareContext(input, article, translation.Content)

            });



            var suggestedMarkdown = ExtractSuggestedMarkdown(aiResponse.Message, input.ArticleContent ?? translation.Content);

            var assistantMessage = await SendAssistantMessageAsync(

                session.Id,

                aiResponse.Message,

                BuildProposalMetadata(input, article.ProjectId, suggestedMarkdown));



            return MapMessage(assistantMessage);

        }

        catch (Exception ex)

        {

            Logger.LogWarning(

                ex,

                "KB editor hooshvare send failed. ArticleId={ArticleId}, SessionId={SessionId}, HooshvareId={HooshvareId}",

                article.Id,

                session.Id,

                binding.HooshvareId);

            throw;

        }

    }



    public virtual async Task<EditorAiVoiceTranscriptionDto> TranscribeVoiceAsync(TranscribeEditorAiVoiceInput input)

    {

        var session = input.SessionId.HasValue

            ? await _chatIntegrationService.GetSessionAsync(input.SessionId.Value)

            : await GetOrCreateSessionEntityAsync(input.ArticleId);



        var article = await _articleRepository.GetAsync(input.ArticleId, includeDetails: true);

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, article.ProjectId);

        await _articleEditorHooshvareResolver.ResolveAsync(article.ProjectId);

        var binding = ResolveSessionBinding(session, article.ProjectId) ?? await ResolveEditorBindingAsync(article.ProjectId);

        var workspaceName = await ResolveRuntimeWorkspaceNameAsync(binding)

            ?? throw new BusinessException(

                KnowledgeBaseErrorCodes.AiWorkspaceNotConfigured,

                L["KnowledgeBase:AiWorkspaceNotConfigured"].Value);



        try

        {

            if (_audioService == null)
            {
                throw new BusinessException(KnowledgeBaseErrorCodes.AiWorkspaceNotConfigured);
            }

            var result = await _audioService.TranscribeAsync(new SufiAITranscriptionRequest

            {

                WorkspaceName = workspaceName,

                AudioData = input.AudioData,

                AudioFormat = input.AudioFormat,

                Language = input.LanguageCode,

                Prompt = input.Prompt

            });



            return new EditorAiVoiceTranscriptionDto

            {

                Text = result.Text,

                Language = result.Language,

                Model = result.ModelId

            };

        }

        catch (Exception ex)

        {

            Logger.LogWarning(

                ex,

                "KB editor transcription failed. ArticleId={ArticleId}, SessionId={SessionId}",

                article.Id,

                session.Id);

            throw;

        }

    }



    public virtual async Task ClearAssistantSessionAsync(Guid sessionId)

    {

        await _chatIntegrationService.CloseSessionAsync(sessionId, new CloseChatSessionInput

        {

            ClosedByUserId = CurrentUser.Id

        });

    }



    protected virtual async Task<ChatSessionDto> GetOrCreateSessionEntityAsync(Guid articleId)

    {

        var session = await GetOrCreateAssistantSessionAsync(articleId);

        return await _chatIntegrationService.GetSessionAsync(session.SessionId);

    }



    protected virtual async Task<string?> ResolveRuntimeWorkspaceNameAsync(HelpDeskAiBindingResultDto binding)

    {

        if (binding.WorkspaceId == Guid.Empty)

        {

            return null;

        }



        var runtime = await _workspaceRuntimeResolver.TryResolveAsync(binding.WorkspaceId);

        return runtime?.WorkspaceName;

    }



    public virtual Task<ArticleEditorHooshvareDto> GetArticleEditorHooshvareAsync(Guid projectId)

    {

        return _articleEditorHooshvareResolver.ResolveAsync(projectId);

    }



    protected virtual async Task<HelpDeskAiBindingResultDto> ResolveEditorBindingAsync(Guid projectId)

    {

        var definition = await _articleEditorHooshvareResolver.ResolveAsync(projectId);

        var binding = await _workspaceResolver.ResolveAsync(projectId, HelpDeskAiWorkspacePurpose.ContentEditing);

        binding.HooshvareId = definition.Id;

        binding.HooshvareName = definition.DisplayName;

        binding.WorkspaceId = definition.WorkspaceId;

        binding.WorkspaceName = definition.WorkspaceName;

        binding.AssignmentValue = definition.Id.ToString("D");

        binding.Purpose = HelpDeskAiWorkspacePurpose.ContentEditing;

        binding.Readiness = definition.WorkspaceId == Guid.Empty

            ? HelpDeskAiBindingReadiness.MissingWorkspace

            : HelpDeskAiBindingReadiness.Ready;

        if (binding.Source == HelpDeskAiBindingSource.Missing)

        {

            binding.Source = HelpDeskAiBindingSource.TenantDefault;

        }



        if (!binding.IsReady)

        {

            throw new BusinessException(

                    KnowledgeBaseErrorCodes.AiWorkspaceNotConfigured,

                    L["KnowledgeBase:AiWorkspaceNotConfigured"].Value)

                .WithData("ProjectId", projectId)

                .WithData("Purpose", HelpDeskAiWorkspacePurpose.ContentEditing)

                .WithData("HooshvareId", binding.HooshvareId)

                .WithData("Readiness", binding.Readiness.ToString());

        }



        return binding;

    }



    protected virtual ExtraPropertyDictionary BuildSessionExtraProperties(HelpDeskAiBindingResultDto binding)

    {

        var extraProperties = new ExtraPropertyDictionary

        {

            [SessionPurposeKey] = binding.Purpose.ToString()

        };



        if (!string.IsNullOrWhiteSpace(binding.HooshvareName))

        {

            extraProperties[SessionHooshvareNameKey] = binding.HooshvareName.Trim();

        }



        if (binding.ProjectId.HasValue)

        {

            extraProperties[SessionProjectIdKey] = binding.ProjectId.Value.ToString("D");

        }



        return extraProperties;

    }



    protected virtual HelpDeskAiBindingResultDto? ResolveSessionBinding(ChatSessionDto session, Guid projectId)

    {

        if (!session.AssistantWorkspaceId.HasValue || !session.AssistantId.HasValue)

        {

            return null;

        }



        var purpose = HelpDeskAiWorkspacePurpose.ContentEditing;

        var purposeValue = ReadExtraPropertyString(session.ExtraProperties, SessionPurposeKey);

        if (Enum.TryParse<HelpDeskAiWorkspacePurpose>(purposeValue, out var parsedPurpose))

        {

            purpose = parsedPurpose;

        }



        return new HelpDeskAiBindingResultDto

        {

            ProjectId = projectId,

            Purpose = purpose,

            HooshvareId = session.AssistantId,

            HooshvareName = ReadExtraPropertyString(session.ExtraProperties, SessionHooshvareNameKey) ?? string.Empty,

            WorkspaceId = session.AssistantWorkspaceId.Value,

            WorkspaceName = session.AssistantWorkspaceName ?? string.Empty,

            Source = HelpDeskAiBindingSource.Project,

            Readiness = HelpDeskAiBindingReadiness.Ready,

            AssignmentValue = session.AssistantId.Value.ToString("D")

        };

    }



    protected virtual string? ReadExtraPropertyString(

        IReadOnlyDictionary<string, object?> extraProperties,

        string key)

    {

        return extraProperties.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value?.ToString())

            ? value.ToString()!.Trim()

            : null;

    }



    /// <summary>
    /// Commits the operator line before the model call. The assistant transcript
    /// then looks up <c>Chat.Messages</c> by operation id on its own connection.
    /// An uncommitted insert in the request transaction makes that lookup wait
    /// until the SQL command timeout, and the model reply is never stored.
    /// </summary>
    protected virtual async Task CommitOperatorTurnAsync(Guid sessionId, string message)

    {

        using var unitOfWork = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        await SendUserMessageAsync(sessionId, message);

        await unitOfWork.CompleteAsync();

    }

    protected virtual async Task<ChatMessageDto> SendUserMessageAsync(Guid sessionId, string message)

    {

        var messageId = await _chatIntegrationService.PostOperatorMessageAsync(new PostOperatorMessageInput

        {

            SessionId = sessionId,

            Body = message,

            SenderUserId = CurrentUser.Id,

            AccessMode = AccessMode.Internal,

            IsInternal = false

        });



        return new ChatMessageDto

        {

            Id = messageId,

            SessionId = sessionId,

            Body = message,

            SenderKind = ChatMessageSenderKind.Operator,

            SenderUserId = CurrentUser.Id,

            CreationTime = Clock.Now

        };

    }



    protected virtual async Task<ChatMessageDto> SendAssistantMessageAsync(Guid sessionId, string message, EditorAiProposalMetadata metadata)

    {

        var extraProperties = new ExtraPropertyDictionary

        {

            [MessageProposalKey] = metadata

        };



        var messageId = await _chatIntegrationService.PostBotMessageAsync(new PostBotMessageInput

        {

            SessionId = sessionId,

            Body = message,

            AccessMode = AccessMode.Internal,

            IsInternal = false,

            ExtraProperties = extraProperties,

            OperationId = Guid.NewGuid()

        });



        var dto = new ChatMessageDto

        {

            Id = messageId,

            SessionId = sessionId,

            Body = message,

            SenderKind = ChatMessageSenderKind.Assistant,

            CreationTime = Clock.Now

        };



        foreach (var property in extraProperties)

        {

            dto.ExtraProperties[property.Key] = property.Value;

        }



        return dto;

    }



    protected virtual async Task<List<HooshvareChatMessageDto>> BuildConversationHistoryAsync(Guid sessionId)

    {

        var messages = await _chatIntegrationService.GetMessagesAsync(new GetChatMessageListInput

        {

            SessionId = sessionId,

            IncludeInternal = false,

            SkipCount = 0,

            MaxResultCount = 20

        });



        return messages.Items

            .OrderBy(x => x.CreationTime)

            .Select(x => new HooshvareChatMessageDto

            {

                Role = x.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",

                Content = x.Body

            })

            .ToList();

    }



    protected virtual string BuildUserPrompt(SendEditorAiMessageInput input, Articles.KBArticle article)

    {

        var translation = article.GetPreferredTranslation(input.LanguageCode);

        var content = input.ArticleContent ?? translation.Content;

        var selectedMarkdown = ResolveSelectedMarkdown(input, content);

        var versionId = ResolveVersionId(input, article);

        return $$"""

Action: {{input.Action}}

ProjectId: {{article.ProjectId}}

ArticleId: {{article.Id}}

VersionId: {{versionId?.ToString("D") ?? $"current-draft:{article.ConcurrencyStamp}"}}

CategoryId: {{article.CategoryId}}

Title: {{input.ArticleTitle ?? translation.Title}}

Slug: {{input.ArticleSlug ?? translation.Slug}}

Language: {{input.LanguageCode}}



User request:

{{input.Message}}



Selected markdown:

{{selectedMarkdown}}



Current article markdown:

{{content}}

""";

    }



    protected virtual string BuildHooshvareContext(

        SendEditorAiMessageInput input,

        Articles.KBArticle article,

        string persistedContent)

    {

        var body = string.IsNullOrWhiteSpace(input.ArticleContent ?? persistedContent)

            ? string.Empty

            : input.ArticleContent ?? persistedContent;

        var versionId = ResolveVersionId(input, article);

        return HooshvareRequestContextMetadata.BuildJson(

            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)

            {

                ["projectId"] = article.ProjectId.ToString("D"),

                ["articleId"] = article.Id.ToString("D"),

                ["versionId"] = versionId?.ToString("D") ?? $"current-draft:{article.ConcurrencyStamp}",

                ["body"] = string.IsNullOrWhiteSpace(body) ? "(empty)" : body,

                ["selectedMarkdown"] = ResolveSelectedMarkdown(input, body),

                ["culture"] = input.LanguageCode,

                ["operation"] = input.Action.ToString()

            });

    }



    protected virtual Guid? ResolveVersionId(SendEditorAiMessageInput input, Articles.KBArticle article)

    {

        if (input.VersionId.HasValue && input.VersionId.Value != Guid.Empty)

        {

            return input.VersionId;

        }



        var languageMatches = article.Versions

            .Where(version =>

                string.IsNullOrWhiteSpace(input.LanguageCode) ||

                string.Equals(version.LanguageCode, input.LanguageCode, StringComparison.OrdinalIgnoreCase))

            .OrderByDescending(version => version.VersionNumber)

            .ToList();



        return languageMatches.FirstOrDefault()?.Id

            ?? article.Versions.OrderByDescending(version => version.VersionNumber).FirstOrDefault()?.Id;

    }



    protected virtual string ResolveSelectedMarkdown(SendEditorAiMessageInput input, string articleContent)

    {

        return string.IsNullOrWhiteSpace(input.SelectedMarkdown) ? articleContent : input.SelectedMarkdown;

    }



    protected virtual EditorAiProposalMetadata BuildProposalMetadata(

        SendEditorAiMessageInput input,

        Guid projectId,

        string suggestedMarkdown)

    {

        return new EditorAiProposalMetadata

        {

            ArticleId = input.ArticleId,

            ProjectId = projectId,

            Action = input.Action,

            OriginalMarkdown = input.ArticleContent,

            SuggestedMarkdown = suggestedMarkdown,

            RequiresDiffReview = true,

            SelectionStart = input.SelectionStart,

            SelectionEnd = input.SelectionEnd

        };

    }



    protected virtual string ExtractSuggestedMarkdown(string aiContent, string fallbackMarkdown)

    {

        if (string.IsNullOrWhiteSpace(aiContent))

        {

            return fallbackMarkdown;

        }



        var trimmed = aiContent.Trim();

        if (trimmed.StartsWith("```", StringComparison.Ordinal))

        {

            var firstLineEnd = trimmed.IndexOf('\n');

            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);

            if (firstLineEnd >= 0 && lastFence > firstLineEnd)

            {

                return trimmed.Substring(firstLineEnd + 1, lastFence - firstLineEnd - 1).Trim();

            }

        }



        return trimmed;

    }



    protected virtual async Task<EditorAiSessionDto> MapSessionAsync(

        ChatSessionDto session,

        Guid articleId,

        Guid projectId,

        HelpDeskAiBindingResultDto binding)

    {

        var workspaceName = await ResolveRuntimeWorkspaceNameAsync(binding) ?? binding.WorkspaceName;

        return new EditorAiSessionDto

        {

            SessionId = session.Id,

            ArticleId = articleId,

            ProjectId = projectId,

            HooshvareId = binding.HooshvareId,

            HooshvareName = binding.HooshvareName,

            WorkspaceId = binding.WorkspaceId == Guid.Empty ? null : binding.WorkspaceId,

            WorkspaceName = workspaceName,

            Purpose = binding.Purpose.ToString(),

            Title = session.Title ?? string.Empty,

            AccessMode = session.AccessMode.ToString(),

            ConversationKind = session.ConversationKind.ToString(),

            ChannelOrigin = session.ChannelOrigin.ToString()

        };

    }



    protected virtual EditorAiMessageDto MapMessage(ChatMessageDto message)

    {

        var metadata = ReadExtraProperty<EditorAiProposalMetadata>(message.ExtraProperties, MessageProposalKey);

        return new EditorAiMessageDto

        {

            Id = message.Id,

            SessionId = message.SessionId,

            Role = message.SenderKind == ChatMessageSenderKind.Assistant ? "assistant" : "user",

            SenderKind = message.SenderKind.ToString(),

            Content = message.Body,

            CreationTime = message.CreationTime,

            SuggestedMarkdown = metadata?.SuggestedMarkdown,

            OriginalMarkdown = metadata?.OriginalMarkdown,

            RequiresDiffReview = metadata?.RequiresDiffReview ?? false,

            Action = metadata?.Action

        };

    }



    protected virtual T? ReadExtraProperty<T>(

        IReadOnlyDictionary<string, object?> extraProperties,

        string key)

    {

        if (!extraProperties.TryGetValue(key, out var value) || value == null)

        {

            return default;

        }



        if (value is T typedValue)

        {

            return typedValue;

        }



        try

        {

            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value));

        }

        catch (JsonException)

        {

            return default;

        }

    }

}

