using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;

public class BotTelegramCredentialReader : IBotTelegramCredentialReader, ITransientDependency
{
    protected IBotChannelBindingRepository Repository { get; }
    protected IStringEncryptionService Encryption { get; }
    protected IDataFilter DataFilter { get; }

    public BotTelegramCredentialReader(
        IBotChannelBindingRepository repository,
        IStringEncryptionService encryption,
        IDataFilter dataFilter)
    {
        Repository = repository;
        Encryption = encryption;
        DataFilter = dataFilter;
    }

    public virtual async Task<BotTelegramCredential?> FindAsync(Guid bindingId, CancellationToken cancellationToken = default)
    {
        BotChannelBinding? binding;
        using (DataFilter.Disable<IMultiTenant>())
        {
            binding = await Repository.FindAsync(bindingId, cancellationToken: cancellationToken);
        }

        if (binding == null || !binding.IsEnabled)
        {
            return null;
        }

        var secrets = BotChannelSecrets.Decrypt(Encryption, binding.EncryptedSecretsBlob);
        if (string.IsNullOrWhiteSpace(secrets.BotToken))
        {
            return null;
        }

        return new BotTelegramCredential
        {
            BindingId = binding.Id,
            TenantId = binding.TenantId,
            BotToken = secrets.BotToken
        };
    }
}
