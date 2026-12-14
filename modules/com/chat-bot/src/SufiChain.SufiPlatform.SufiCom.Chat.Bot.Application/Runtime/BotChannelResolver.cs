using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public interface IBotChannelResolver
{
    Task<BotChannelBinding?> FindEnabledBindingAsync(string bindingKey);
}

public class BotChannelResolver : IBotChannelResolver
{
    protected IBotChannelBindingRepository BindingRepository { get; }

    public BotChannelResolver(IBotChannelBindingRepository bindingRepository)
    {
        BindingRepository = bindingRepository;
    }

    public virtual async Task<BotChannelBinding?> FindEnabledBindingAsync(string bindingKey)
    {
        if (string.IsNullOrWhiteSpace(bindingKey))
        {
            return null;
        }

        var binding = await BindingRepository.FindByBindingKeyAsync(bindingKey.Trim());
        if (binding == null || !binding.IsEnabled)
        {
            return binding;
        }

        return binding;
    }
}
