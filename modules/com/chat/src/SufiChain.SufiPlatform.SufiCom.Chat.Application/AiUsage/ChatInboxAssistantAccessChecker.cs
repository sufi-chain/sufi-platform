using Microsoft.Extensions.DependencyInjection;

using SufiChain.SufiPlatform.Identity;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;

using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

using SufiChain.SufiPlatform.SufiCom.Chat.Settings;

using Volo.Abp;

using Volo.Abp.DependencyInjection;

using Volo.Abp.Settings;

using Volo.Abp.Users;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

using Volo.Abp.Features;



namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;



public class ChatInboxAssistantAccessChecker : IChatInboxAssistantAccessChecker, ITransientDependency

{

    protected ISettingProvider SettingProvider { get; }

    protected IHooshvareCatalogAppService? HooshvareCatalogAppService { get; }

    protected IIdentityRoleRepository RoleRepository { get; }

    protected ICurrentUser CurrentUser { get; }

    protected IFeatureChecker? FeatureChecker { get; }



    public ChatInboxAssistantAccessChecker(

        ISettingProvider settingProvider,

        IHooshvareCatalogAppService hooshvareCatalogAppService,

        IIdentityRoleRepository roleRepository,

        ICurrentUser currentUser)

    {

        SettingProvider = settingProvider;

        HooshvareCatalogAppService = hooshvareCatalogAppService;

        RoleRepository = roleRepository;

        CurrentUser = currentUser;

    }



    public ChatInboxAssistantAccessChecker(

        ISettingProvider settingProvider,

        IHooshvareCatalogAppService hooshvareCatalogAppService,

        IIdentityRoleRepository roleRepository,

        ICurrentUser currentUser,

        IFeatureChecker? featureChecker)

        : this(settingProvider, hooshvareCatalogAppService, roleRepository, currentUser)

    {

        FeatureChecker = featureChecker;

    }



    public ChatInboxAssistantAccessChecker(

        ISettingProvider settingProvider,

        IIdentityRoleRepository roleRepository,

        ICurrentUser currentUser,

        IServiceProvider serviceProvider)

    {

        SettingProvider = settingProvider;

        RoleRepository = roleRepository;

        CurrentUser = currentUser;

        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();

        FeatureChecker = serviceProvider.GetService<IFeatureChecker>();

    }





    public virtual bool AppliesTo(CreateChatSessionInput input)

    {

        return input.ConversationKind == ConversationKind.Assistant

               && input.AccessMode == AccessMode.PublicAuthenticated

               && input.Origin == ChatSessionOrigin.Default

               && !input.ExternalOrchestration;

    }



    public virtual bool AppliesTo(ChatSession session)

    {

        return session.ConversationKind == ConversationKind.Assistant

               && session.AccessMode == AccessMode.PublicAuthenticated

               && session.GetOrigin() == ChatSessionOrigin.Default

               && !session.IsExternallyOrchestrated();

    }



    public virtual async Task<bool> CanAccessAsync(Guid? assistantId)

    {

        if (!CurrentUser.IsAuthenticated || HooshvareCatalogAppService is null)

        {

            return false;

        }



        var hooshvare = assistantId.HasValue && assistantId.Value != Guid.Empty

            ? await HooshvareCatalogAppService.GetAsync(assistantId.Value)

            : await HooshvareCatalogAppService.GetByKeyAsync(ChatHooshvareKeys.PublicAssistant.Key);



        if (hooshvare.Kind == HooshvareKind.Agent &&

            string.Equals(hooshvare.Key, ChatHooshvareKeys.HomeAgent.Key, StringComparison.Ordinal))

        {

            return FeatureChecker != null &&

                   await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents);

        }



        if (hooshvare.Kind != HooshvareKind.Assistant ||

            !hooshvare.IsPublic ||

            string.IsNullOrWhiteSpace(hooshvare.Key))

        {

            return false;

        }



        var legacyKeys = ChatInboxAssistantKeys.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantKeys));

        var rules = ChatInboxAssistantAccessRules.Parse(

            await SettingProvider.GetOrNullAsync(ChatSettingNames.Ai.InboxAssistantAccessRules),

            legacyKeys);

        var rule = rules.FirstOrDefault(item =>

            string.Equals(item.Key, hooshvare.Key, StringComparison.Ordinal));



        if (rule == null)

        {

            return false;

        }



        if (rule.RoleIds.Count == 0)

        {

            return true;

        }



        if (!CurrentUser.Roles.Any())

        {

            return false;

        }



        var roles = await RoleRepository.GetListAsync(rule.RoleIds);

        var currentRoleNames = CurrentUser.Roles.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return roles.Any(role => currentRoleNames.Contains(role.Name));

    }



    public virtual async Task EnsureCanAccessAsync(Guid? assistantId)

    {

        if (!await CanAccessAsync(assistantId))

        {

            throw new BusinessException(ChatErrorCodes.InboxAssistantAccessDenied);

        }

    }



    public virtual Task EnsureCanAccessAsync(ChatSession session)

    {

        return AppliesTo(session)

            ? EnsureCanAccessAsync(session.GetAssistantId())

            : Task.CompletedTask;

    }

}

