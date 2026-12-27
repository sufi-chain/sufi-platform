using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Ai;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Permissions;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;

public class LiveChatInboxAppService : SufiApplicationService, ILiveChatInboxAppService
{
    private readonly ILiveChatInboxConfigRepository _repository;
    private readonly ILiveChatInboxAiBindingResolver _aiBindingResolver;

    public LiveChatInboxAppService(
        ILiveChatInboxConfigRepository repository,
        ILiveChatInboxAiBindingResolver aiBindingResolver)
    {
        _repository = repository;
        _aiBindingResolver = aiBindingResolver;
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<LiveChatInboxConfigDto> GetAsync(Guid id)
    {
        var inbox = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, inbox.ProjectId);
        return await MapToDtoAsync(inbox);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<PagedResultDto<LiveChatInboxConfigDto>> GetListAsync(GetLiveChatInboxesInput input)
    {
        if (input.ProjectId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                .WithData("Reason", "ProjectId is required");
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        var all = await _repository.GetListByProjectAsync(input.ProjectId, includeInactive: input.IncludeInactive);

        var paged = all
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .ToList();

        var items = new List<LiveChatInboxConfigDto>();
        foreach (var inbox in paged)
        {
            items.Add(await MapToDtoAsync(inbox));
        }

        return new PagedResultDto<LiveChatInboxConfigDto>(all.Count, items);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<ListResultDto<LiveChatInboxConfigDto>> GetListByProjectAsync(Guid projectId, bool includeInactive = false)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                .WithData("Reason", "ProjectId is required");
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var all = await _repository.GetListByProjectAsync(projectId, includeInactive);
        var items = new List<LiveChatInboxConfigDto>();
        foreach (var inbox in all)
        {
            items.Add(await MapToDtoAsync(inbox));
        }

        return new ListResultDto<LiveChatInboxConfigDto>(items);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<LiveChatInboxConfigDto> CreateAsync(CreateLiveChatInboxInput input)
    {
        input.Slug = RequireSlug(input.Slug, input.Name);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, input.ProjectId);
        await ValidateSlugAsync(input.ProjectId, input.Slug, excludingId: null);
        NormalizeDisabledAi(input);

        var inbox = new LiveChatInboxConfig(
            GuidGenerator.Create(),
            input.ProjectId,
            input.Name,
            input.Slug,
            input.AllowAnonymous,
            input.AiEnabled,
            CurrentTenant.Id,
            input.DefaultAiHooshvareId);

        inbox.SetRequireContactBeforeChat(input.RequireContactBeforeChat);
        await EnsurePublishedIntakeAsync(input.IntakeFormDefinitionId, currentId: null);
        inbox.SetIntake(input.IntakeFormDefinitionId, input.LanguageStepEnabled, input.OfferedLanguages);
        inbox.SetWidgetOptions(input.WidgetOptions);
        ApplyMutable(inbox, input.AllowedOrigins, input.InitialHandoffMode, input.AllowOperatorToAiHandoff,
            input.AllowAiToOperatorHandoff, input.AllowCreateTicket, input.AutoCreateTicketOnClose,
            input.MaxAiRepliesPerSession, input.MaxAiTokensPerSession, input.MaxAttachmentBytesPerSession);

        if (input.IsActive)
        {
            inbox.Activate();
        }
        else
        {
            inbox.Deactivate();
        }

        await _repository.InsertAsync(inbox, autoSave: true);
        return await MapToDtoAsync(inbox);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<LiveChatInboxConfigDto> UpdateAsync(Guid id, UpdateLiveChatInboxInput input)
    {
        var inbox = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, inbox.ProjectId);
        NormalizeDisabledAi(input);
        input.Slug = RequireSlug(input.Slug, input.Name);
        inbox.SetName(input.Name);
        inbox.SetSlug(input.Slug);
        await ValidateSlugAsync(inbox.ProjectId, input.Slug, excludingId: inbox.Id);

        inbox.SetAnonymousPolicy(input.AllowAnonymous);
        inbox.SetRequireContactBeforeChat(input.RequireContactBeforeChat);
        await EnsurePublishedIntakeAsync(input.IntakeFormDefinitionId, inbox.IntakeFormDefinitionId);
        inbox.SetIntake(input.IntakeFormDefinitionId, input.LanguageStepEnabled, input.OfferedLanguages);
        inbox.SetAiPolicy(input.AiEnabled, input.DefaultAiHooshvareId);
        inbox.SetAllowedOrigins(input.AllowedOrigins ?? new List<string>());
        inbox.SetHandoffStrategy(
            input.InitialHandoffMode,
            input.AllowOperatorToAiHandoff,
            input.AllowAiToOperatorHandoff,
            input.AllowCreateTicket,
            input.AutoCreateTicketOnClose);
        inbox.SetLimitOverrides(input.MaxAiRepliesPerSession, input.MaxAiTokensPerSession, input.MaxAttachmentBytesPerSession);
        inbox.SetWidgetOptions(input.WidgetOptions);

        if (input.IsActive)
        {
            inbox.Activate();
        }
        else
        {
            inbox.Deactivate();
        }

        await _repository.UpdateAsync(inbox);
        return await MapToDtoAsync(inbox);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var inbox = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, inbox.ProjectId);
        await _repository.DeleteAsync(id);
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<LiveChatInboxConfigDto> RotateEmbedTokenAsync(Guid id)
    {
        var inbox = await _repository.GetAsync(id);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, inbox.ProjectId);
        inbox.RotateEmbedToken();
        await _repository.UpdateAsync(inbox);
        return await MapToDtoAsync(inbox);
    }

    protected virtual string RequireSlug(string? slug, string? name)
    {
        if (!string.IsNullOrWhiteSpace(slug))
        {
            return slug.Trim();
        }

        var fromName = LiveChatInboxSlug.TryFromName(name);
        if (!string.IsNullOrWhiteSpace(fromName))
        {
            return fromName;
        }

        throw new BusinessException(LiveChatErrorCodes.SlugRequired);
    }

    protected virtual async Task ValidateSlugAsync(Guid projectId, string slug, Guid? excludingId)
    {
        if (await _repository.SlugExistsAsync(projectId, slug, excludingId))
        {
            throw new BusinessException(LiveChatErrorCodes.InboxNotFound)
                .WithData("Reason", "Slug already used by another inbox in this project")
                .WithData("Slug", slug);
        }
    }

    protected virtual void ApplyMutable(
        LiveChatInboxConfig inbox,
        List<string> allowedOrigins,
        LiveChatInitialHandoffMode initialHandoffMode,
        bool allowOperatorToAiHandoff,
        bool allowAiToOperatorHandoff,
        bool allowCreateTicket,
        bool autoCreateTicketOnClose,
        int? maxAiRepliesPerSession,
        int? maxAiTokensPerSession,
        long? maxAttachmentBytesPerSession)
    {
        inbox.SetAllowedOrigins(allowedOrigins ?? new List<string>());
        inbox.SetHandoffStrategy(
            initialHandoffMode,
            allowOperatorToAiHandoff,
            allowAiToOperatorHandoff,
            allowCreateTicket,
            autoCreateTicketOnClose);
        inbox.SetLimitOverrides(maxAiRepliesPerSession, maxAiTokensPerSession, maxAttachmentBytesPerSession);
    }

    protected virtual void NormalizeDisabledAi(CreateLiveChatInboxInput input)
    {
        if (input.AiEnabled)
        {
            return;
        }

        var normalized = LiveChatInboxConfig.NormalizeDisabledAi(
            input.InitialHandoffMode,
            input.AllowOperatorToAiHandoff);
        input.InitialHandoffMode = normalized.Mode;
        input.AllowOperatorToAiHandoff = normalized.AllowOperatorToAiHandoff;
    }

    protected virtual void NormalizeDisabledAi(UpdateLiveChatInboxInput input)
    {
        if (input.AiEnabled)
        {
            return;
        }

        var normalized = LiveChatInboxConfig.NormalizeDisabledAi(
            input.InitialHandoffMode,
            input.AllowOperatorToAiHandoff);
        input.InitialHandoffMode = normalized.Mode;
        input.AllowOperatorToAiHandoff = normalized.AllowOperatorToAiHandoff;
    }

    [Authorize(LiveChatPermissions.ManageInboxes)]
    public virtual async Task<ListResultDto<LiveChatPublishedIntakeFormDto>> GetPublishedIntakeFormsAsync()
    {
        var forms = LazyServiceProvider.LazyGetRequiredService<IFormDefinitionIntegrationService>();
        var published = await forms.GetPublishedListAsync();
        var items = published
            .Where(form => form.IsActive && form.PublishState == FormPublishState.Published)
            .Select(form => new LiveChatPublishedIntakeFormDto
            {
                Id = form.Id,
                Title = string.IsNullOrWhiteSpace(form.DisplayName) ? form.Name : form.DisplayName
            })
            .ToList();
        return new ListResultDto<LiveChatPublishedIntakeFormDto>(items);
    }

    protected virtual async Task EnsurePublishedIntakeAsync(Guid? selected, Guid? currentId)
    {
        if (selected is null || selected == Guid.Empty)
        {
            return;
        }

        var published = await GetPublishedIntakeFormsAsync();
        var ids = published.Items.Select(form => form.Id).ToHashSet();
        if (!LiveChatIntakeFormPicker.IsAllowed(selected, currentId, ids))
        {
            throw new BusinessException(LiveChatErrorCodes.IntakeFormNotPublished);
        }
    }

    [Authorize(HelpDeskPermissions.Settings.Manage)]
    public virtual async Task<ListResultDto<LiveChatDefaultInboxChoiceDto>> GetDefaultInboxChoicesAsync()
    {
        var inboxes = await _repository.GetListAsync();
        var projects = await LazyServiceProvider
            .LazyGetRequiredService<IRepository<HelpDeskProject, Guid>>()
            .GetListAsync();
        var names = projects.ToDictionary(project => project.Id, project => project.Name);
        var choices = LiveChatDefaultInboxRules.ForPicker(inboxes.Select(inbox => new LiveChatDefaultInboxCandidate(
            inbox.Id,
            inbox.Name,
            inbox.ProjectId,
            names.TryGetValue(inbox.ProjectId, out var name) ? name : string.Empty,
            inbox.IsActive,
            inbox.AllowAnonymous,
            !string.IsNullOrWhiteSpace(inbox.EmbedToken),
            inbox.AiEnabled,
            inbox.InitialHandoffMode)));

        return new ListResultDto<LiveChatDefaultInboxChoiceDto>(choices.Select(choice => new LiveChatDefaultInboxChoiceDto
        {
            Id = choice.Id,
            Name = choice.Name,
            ProjectName = choice.ProjectName,
            AiEnabled = choice.AiEnabled,
            InitialHandoffMode = choice.InitialHandoffMode,
            WarnsAnonymousVisitorsSeeTeamOnly = LiveChatDefaultInboxRules.WarnsAnonymousVisitorsSeeTeamOnly(choice),
            Label = choice.Name + " · " + choice.ProjectName
                + " · " + (choice.AiEnabled ? L["Yes"] : L["No"])
                + " · " + L["LiveChatInitialHandoffMode:" + choice.InitialHandoffMode]
        }).ToList());
    }

    protected virtual async Task<LiveChatInboxConfigDto> MapToDtoAsync(LiveChatInboxConfig inbox)
    {
        var binding = inbox.AiEnabled
            ? await _aiBindingResolver.ResolveAsync(inbox.ProjectId, inbox.DefaultAiHooshvareId)
            : new HelpDeskAiBindingResultDto();
        var requireOperatorForAnonymous = await SettingProvider.IsTrueAsync(
            ChatSettingNames.Ai.RequireOperatorForAnonymousHandoff);
        var reachability = LiveChatAiReachabilityRules.Evaluate(
            inbox.AiEnabled,
            inbox.InitialHandoffMode,
            inbox.AllowOperatorToAiHandoff,
            inbox.AllowAnonymous,
            requireOperatorForAnonymous,
            binding.IsReady);

        return new LiveChatInboxConfigDto
        {
            Id = inbox.Id,
            TenantId = inbox.TenantId,
            ProjectId = inbox.ProjectId,
            Name = inbox.Name,
            Slug = inbox.Slug,
            IsActive = inbox.IsActive,
            AllowAnonymous = inbox.AllowAnonymous,
            RequireContactBeforeChat = inbox.RequireContactBeforeChat,
            AiEnabled = inbox.AiEnabled,
            AiReachability = reachability.State,
            AiReachabilityReason = reachability.Reason,
            RequireOperatorForAnonymousAi = requireOperatorForAnonymous,
            DefaultAiHooshvareId = inbox.DefaultAiHooshvareId,
            EffectiveAiWorkspaceId = binding.IsReady ? binding.WorkspaceId : null,
            EffectiveAiWorkspaceName = binding.IsReady ? binding.WorkspaceName : null,
            EffectiveAiHooshvareName = binding.HooshvareName,
            UsesProjectAiFallback = !inbox.DefaultAiHooshvareId.HasValue || inbox.DefaultAiHooshvareId == Guid.Empty,
            AllowedOrigins = inbox.AllowedOrigins.ToList(),
            EmbedToken = inbox.EmbedToken,
            MaxAiRepliesPerSession = inbox.MaxAiRepliesPerSession,
            MaxAiTokensPerSession = inbox.MaxAiTokensPerSession,
            MaxAttachmentBytesPerSession = inbox.MaxAttachmentBytesPerSession,
            InitialHandoffMode = inbox.InitialHandoffMode,
            AllowOperatorToAiHandoff = inbox.AllowOperatorToAiHandoff,
            AllowAiToOperatorHandoff = inbox.AllowAiToOperatorHandoff,
            AllowCreateTicket = inbox.AllowCreateTicket,
            AutoCreateTicketOnClose = inbox.AutoCreateTicketOnClose,
            WidgetOptions = (inbox.WidgetOptions ?? LiveChatWidgetOptions.CreateDefault()).Clone(),
            IntakeFormDefinitionId = inbox.IntakeFormDefinitionId,
            LanguageStepEnabled = inbox.LanguageStepEnabled,
            OfferedLanguages = inbox.OfferedLanguages.ToList(),
            IsDefaultForPublicPage = LiveChatDefaultInboxRules.IsDefault(
                inbox.Id,
                LiveChatDefaultInboxSetting.Parse(
                    await SettingProvider.GetOrNullAsync(HelpDeskSettings.LiveChatDefaultInboxId))),
            CreationTime = inbox.CreationTime,
            CreatorId = inbox.CreatorId,
            LastModificationTime = inbox.LastModificationTime,
            LastModifierId = inbox.LastModifierId
        };
    }
}
