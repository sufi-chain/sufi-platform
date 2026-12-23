using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinitionAppService : ChatBotAppService, IBotDefinitionAppService
{
    protected IBotDefinitionRepository Repository { get; }
    protected IBotIntakeFlowRepository FlowRepository { get; }
    protected IBotChannelBindingRepository BindingRepository { get; }
    protected BotDefinitionManager Manager { get; }
    protected IStringEncryptionService StringEncryption { get; }

    public BotDefinitionAppService(
        IBotDefinitionRepository repository,
        IBotIntakeFlowRepository flowRepository,
        IBotChannelBindingRepository bindingRepository,
        BotDefinitionManager manager,
        IStringEncryptionService stringEncryption)
    {
        Repository = repository;
        FlowRepository = flowRepository;
        BindingRepository = bindingRepository;
        Manager = manager;
        StringEncryption = stringEncryption;
    }

    [Authorize(ChatBotPermissions.Bots.Default)]
    public virtual async Task<BotDefinitionDto> GetAsync(Guid id)
    {
        await CheckEnabledAsync();
        return ChatBotApplicationMappers.ToDto(await Repository.GetAsync(id));
    }

    [Authorize(ChatBotPermissions.Bots.Default)]
    public virtual async Task<PagedResultDto<BotDefinitionDto>> GetListAsync(GetBotDefinitionsInput input)
    {
        await CheckEnabledAsync();
        var query = await Repository.GetQueryableAsync();
        if (!input.Filter.IsNullOrWhiteSpace())
        {
            var filter = input.Filter.Trim();
            query = query.Where(bot => bot.Name.Contains(filter) || bot.Slug.Contains(filter));
        }

        if (input.IsEnabled.HasValue)
        {
            query = query.Where(bot => bot.IsEnabled == input.IsEnabled.Value);
        }

        query = query.OrderBy(bot => bot.Name);
        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query.Skip(input.SkipCount).Take(input.MaxResultCount));
        return new PagedResultDto<BotDefinitionDto>(total, items.Select(ChatBotApplicationMappers.ToDto).ToList());
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotDefinitionDto> CreateAsync(CreateBotDefinitionInput input)
    {
        await CheckEnabledAsync();
        var bot = await Manager.CreateAsync(
            input.Name,
            input.Slug,
            input.DefaultConversationKind,
            input.DefaultAccessMode);
        Apply(bot, input);
        await Repository.InsertAsync(bot, autoSave: true);
        return ChatBotApplicationMappers.ToDto(bot);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotDefinitionDto> UpdateAsync(Guid id, UpdateBotDefinitionInput input)
    {
        await CheckEnabledAsync();
        var bot = await Repository.GetAsync(id);
        await Manager.ChangeSlugAsync(bot, input.Slug);
        bot.SetName(input.Name);
        Apply(bot, input);
        if (input.IsEnabled)
        {
            bot.Enable();
        }
        else
        {
            bot.Disable();
        }

        await Repository.UpdateAsync(bot, autoSave: true);
        return ChatBotApplicationMappers.ToDto(bot);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await CheckEnabledAsync();
        var flows = await FlowRepository.GetListByBotAsync(id);
        if (flows.Count > 0)
        {
            await FlowRepository.DeleteManyAsync(flows);
        }

        var bindings = await BindingRepository.GetListAsync(binding => binding.BotDefinitionId == id);
        foreach (var binding in bindings)
        {
            await RemoveTelegramWebhookAsync(binding);
        }

        if (bindings.Count > 0)
        {
            await BindingRepository.DeleteManyAsync(bindings);
        }

        await Repository.DeleteAsync(id);
    }

    protected virtual async Task RemoveTelegramWebhookAsync(BotChannelBinding binding)
    {
        if (binding.ChannelType != BotChannelType.Telegram)
        {
            return;
        }

        var setup = LazyServiceProvider.LazyGetService<ITelegramWebhookSetupService>();
        if (setup == null)
        {
            return;
        }

        string? botToken = null;
        try
        {
            botToken = BotChannelSecrets.Decrypt(StringEncryption, binding.EncryptedSecretsBlob).BotToken;
        }
        catch (Exception)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(botToken))
        {
            return;
        }

        try
        {
            await setup.DeleteWebhookAsync(botToken);
        }
        catch (Exception)
        {
            // The binding row is about to be deleted with the bot.
        }
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotDefinitionDto> EnableAsync(Guid id)
    {
        await CheckEnabledAsync();
        var bot = await Repository.GetAsync(id);
        bot.Enable();
        await Repository.UpdateAsync(bot, autoSave: true);
        return ChatBotApplicationMappers.ToDto(bot);
    }

    [Authorize(ChatBotPermissions.Bots.Manage)]
    public virtual async Task<BotDefinitionDto> DisableAsync(Guid id)
    {
        await CheckEnabledAsync();
        var bot = await Repository.GetAsync(id);
        bot.Disable();
        await Repository.UpdateAsync(bot, autoSave: true);
        return ChatBotApplicationMappers.ToDto(bot);
    }

    protected virtual void Apply(BotDefinition bot, CreateBotDefinitionInput input)
    {
        bot.SetWelcomeMessage(input.WelcomeMessage);
        bot.SetCompletionMessage(input.CompletionMessage);
        bot.SetDefaultConversationKind(input.DefaultConversationKind);
        bot.SetDefaultAccessMode(input.DefaultAccessMode);
        bot.SetPromptTemplateName(input.PromptTemplateName);
        bot.SetPromptVariablesJson(input.PromptVariablesJson);
        bot.SetAiWorkspaceName(input.AiWorkspaceName);
        bot.SetAiEnabled(input.AiEnabled);
        bot.SetHandoffMode(input.HandoffMode);
    }
}
