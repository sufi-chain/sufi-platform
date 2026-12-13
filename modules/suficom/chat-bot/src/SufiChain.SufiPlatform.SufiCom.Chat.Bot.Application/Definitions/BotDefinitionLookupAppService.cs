using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;

public class BotDefinitionLookupAppService : ChatBotAppService, IBotDefinitionLookupAppService
{
    protected IBotChannelBindingRepository BindingRepository { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }

    public BotDefinitionLookupAppService(
        IBotChannelBindingRepository bindingRepository,
        IBotDefinitionRepository definitionRepository)
    {
        BindingRepository = bindingRepository;
        DefinitionRepository = definitionRepository;
    }

    [AllowAnonymous]
    public virtual async Task<BotPublicConfigDto> FindByBindingKeyAsync(string bindingKey)
    {
        await CheckEnabledAsync();
        var binding = await BindingRepository.FindByBindingKeyAsync(bindingKey);
        if (binding == null)
        {
            throw new BusinessException(ChatBotErrorCodes.BotNotFound);
        }

        binding.EnsureEnabled();
        var definition = await DefinitionRepository.GetAsync(binding.BotDefinitionId);
        if (!definition.IsEnabled)
        {
            throw new BusinessException(ChatBotErrorCodes.BotDisabled);
        }

        return new BotPublicConfigDto
        {
            BotDefinitionId = definition.Id,
            Name = definition.Name,
            Slug = definition.Slug,
            WelcomeMessage = definition.WelcomeMessage,
            Presentation = binding.Presentation,
            BindingKey = binding.BindingKey
        };
    }
}
