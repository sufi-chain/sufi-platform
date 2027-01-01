using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Settings;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Data;

/// <summary>
/// Ensures a tokenless visitor inbox for the host and every tenant when LiveChat is on.
/// <see cref="HelpDeskSettings.LiveChatDefaultInboxId"/> is the only public-launcher target.
/// The seed writes that setting when it is empty, stale, or points at an inactive inbox;
/// the value is the visitor-support inbox.
/// </summary>
public class DefaultVisitorLiveChatInboxDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    protected IHelpDeskProjectRepository ProjectRepository { get; }
    protected ILiveChatInboxConfigRepository InboxRepository { get; }
    protected ISettingManager SettingManager { get; }
    protected IFeatureChecker FeatureChecker { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IGuidGenerator GuidGenerator { get; }

    public DefaultVisitorLiveChatInboxDataSeedContributor(
        IHelpDeskProjectRepository projectRepository,
        ILiveChatInboxConfigRepository inboxRepository,
        ISettingManager settingManager,
        IFeatureChecker featureChecker,
        ICurrentTenant currentTenant,
        IGuidGenerator guidGenerator)
    {
        ProjectRepository = projectRepository;
        InboxRepository = inboxRepository;
        SettingManager = settingManager;
        FeatureChecker = featureChecker;
        CurrentTenant = currentTenant;
        GuidGenerator = guidGenerator;
    }

    public virtual async Task SeedAsync(DataSeedContext context)
    {
        using (CurrentTenant.Change(context.TenantId))
        {
            if (!await FeatureChecker.IsEnabledAsync(HelpDeskFeatures.Names.LiveChat))
            {
                return;
            }

            if (await HasConfiguredInboxAsync(context.TenantId))
            {
                await EnableCustomerSupportAiOnDefaultInboxAsync(context.TenantId);
                return;
            }

            var project = await EnsureProjectAsync(context.TenantId);
            var inbox = await EnsureInboxAsync(project, context.TenantId);
            if (inbox == null)
            {
                return;
            }

            await EnableCustomerSupportAiAsync(inbox);
            await SaveSettingAsync(context.TenantId, inbox.Id);
        }
    }

    /// <summary>
    /// True only when the stored default inbox id still points at an active inbox.
    /// A stale or inactive id must be reseeded so tokenless /support/chat can resolve again.
    /// </summary>
    protected virtual async Task<bool> HasConfiguredInboxAsync(Guid? tenantId)
    {
        var inboxId = LiveChatDefaultInboxSetting.Parse(await ReadSettingAsync(tenantId));
        if (!inboxId.HasValue)
        {
            return false;
        }

        var inbox = await InboxRepository.FindAsync(inboxId.Value);
        return inbox is { IsActive: true };
    }

    protected virtual async Task<HelpDeskProject> EnsureProjectAsync(Guid? tenantId)
    {
        var existing = await ProjectRepository.FindBySlugAsync(
            HelpDeskVisitorSupport.ProjectSlug,
            includeDetails: false);
        if (existing != null)
        {
            return existing;
        }

        var project = new HelpDeskProject(
            GuidGenerator.Create(),
            HelpDeskVisitorSupport.ProjectName,
            HelpDeskVisitorSupport.ProjectSlug,
            tenantId);
        project.SetDescription("Default visitor live-chat project.");
        project.SetStorageType(StorageType.None);
        project.SetDefaultLanguage("fa");
        project.SetLanguages(
        [
            new HelpDeskProjectLanguageDto
            {
                LanguageCode = "fa",
                DisplayName = "فارسی",
                Direction = LanguageDirection.RTL
            }
        ]);
        await ProjectRepository.InsertAsync(project, autoSave: true);
        return project;
    }

    protected virtual async Task<LiveChatInboxConfig?> EnsureInboxAsync(HelpDeskProject project, Guid? tenantId)
    {
        var existing = await InboxRepository.FindBySlugAsync(project.Id, HelpDeskVisitorSupport.InboxSlug);
        if (existing != null)
        {
            return existing.IsActive && existing.AllowAnonymous ? existing : null;
        }

        var inbox = new LiveChatInboxConfig(
            GuidGenerator.Create(),
            project.Id,
            HelpDeskVisitorSupport.InboxName,
            HelpDeskVisitorSupport.InboxSlug,
            allowAnonymous: true,
            aiEnabled: true,
            tenantId);
        inbox.SetRequireContactBeforeChat(false);
        inbox.SetHandoffStrategy(
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: true,
            allowAiToOperatorHandoff: true,
            allowCreateTicket: true,
            autoCreateTicketOnClose: false);
        await InboxRepository.InsertAsync(inbox, autoSave: true);
        return inbox;
    }

    /// <summary>
    /// The visitor fixture starts with Customer Support Agent so public LiveChat
    /// is an AI conversation. Tenant-chosen inboxes keep their own handoff mode.
    /// </summary>
    protected virtual async Task EnableCustomerSupportAiOnDefaultInboxAsync(Guid? tenantId)
    {
        var inboxId = LiveChatDefaultInboxSetting.Parse(await ReadSettingAsync(tenantId));
        if (!inboxId.HasValue)
        {
            return;
        }

        var inbox = await InboxRepository.FindAsync(inboxId.Value);
        await EnableCustomerSupportAiAsync(inbox);
    }

    protected virtual async Task EnableCustomerSupportAiAsync(LiveChatInboxConfig? inbox)
    {
        if (inbox == null || inbox.Slug != HelpDeskVisitorSupport.InboxSlug)
        {
            return;
        }

        if (inbox.AiEnabled && inbox.InitialHandoffMode == LiveChatInitialHandoffMode.StartWithAi)
        {
            return;
        }

        inbox.SetAiPolicy(true, inbox.DefaultAiHooshvareId);
        inbox.SetHandoffStrategy(
            LiveChatInitialHandoffMode.StartWithAi,
            allowOperatorToAiHandoff: true,
            allowAiToOperatorHandoff: true,
            allowCreateTicket: inbox.AllowCreateTicket,
            autoCreateTicketOnClose: inbox.AutoCreateTicketOnClose);
        await InboxRepository.UpdateAsync(inbox, autoSave: true);
    }

    protected virtual Task<string?> ReadSettingAsync(Guid? tenantId)
    {
        return SettingManager.GetOrNullAsync(
            HelpDeskSettings.LiveChatDefaultInboxId,
            tenantId,
            fallback: false);
    }

    protected virtual Task SaveSettingAsync(Guid? tenantId, Guid inboxId)
    {
        var value = inboxId.ToString("D");
        return tenantId.HasValue
            ? SettingManager.SetForTenantAsync(tenantId.Value, HelpDeskSettings.LiveChatDefaultInboxId, value)
            : SettingManager.SetGlobalAsync(HelpDeskSettings.LiveChatDefaultInboxId, value);
    }
}
