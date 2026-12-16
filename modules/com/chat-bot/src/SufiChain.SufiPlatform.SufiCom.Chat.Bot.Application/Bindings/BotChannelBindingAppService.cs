using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Security.Encryption;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

[Authorize(ChatBotPermissions.Bindings.Manage)]
public class BotChannelBindingAppService : ChatBotAppService, IBotChannelBindingAppService
{
    protected IBotChannelBindingRepository Repository { get; }
    protected IBotDefinitionRepository DefinitionRepository { get; }
    protected IStringEncryptionService StringEncryption { get; }

    public BotChannelBindingAppService(
        IBotChannelBindingRepository repository,
        IBotDefinitionRepository definitionRepository,
        IStringEncryptionService stringEncryption)
    {
        Repository = repository;
        DefinitionRepository = definitionRepository;
        StringEncryption = stringEncryption;
    }

    public virtual async Task<BotChannelBindingDto> GetAsync(Guid id)
    {
        await CheckEnabledAsync();
        return ChatBotApplicationMappers.ToDto(await Repository.GetAsync(id));
    }

    public virtual async Task<ListResultDto<BotChannelBindingDto>> GetListByBotAsync(Guid botDefinitionId)
    {
        await CheckEnabledAsync();
        var items = await Repository.GetListAsync(binding => binding.BotDefinitionId == botDefinitionId);
        return new ListResultDto<BotChannelBindingDto>(items.Select(ChatBotApplicationMappers.ToDto).ToList());
    }

    public virtual async Task<BotChannelBindingDto> CreateAsync(CreateBotChannelBindingInput input)
    {
        await CheckEnabledAsync();
        await EnsureKeyAvailableAsync(input.BindingKey, exceptId: null);
        await DefinitionRepository.GetAsync(input.BotDefinitionId);
        var binding = new BotChannelBinding(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.BotDefinitionId,
            input.ChannelType,
            input.Presentation,
            input.BindingKey);
        binding.SetConnectorName(input.ConnectorName ?? (input.ChannelType == BotChannelType.Telegram ? BotConnectorNames.Telegram : null));
        binding.SetExternalBotId(input.ExternalBotId);
        binding.SetEncryptedSecretsBlob(BotChannelSecrets.Encrypt(StringEncryption, input.Secret, input.BotToken));
        if (!input.IsEnabled)
        {
            binding.Disable();
        }

        await Repository.InsertAsync(binding, autoSave: true);
        var created = ChatBotApplicationMappers.ToDto(binding);
        ApplyWebhookStatus(created, await SyncTelegramWebhookAsync(binding, input.Secret, input.BotToken, removeWhenDisabled: false));
        return created;
    }

    public virtual async Task<BotChannelBindingDto> UpdateAsync(Guid id, UpdateBotChannelBindingInput input)
    {
        await CheckEnabledAsync();
        await EnsureKeyAvailableAsync(input.BindingKey, id);
        var binding = await Repository.GetAsync(id);
        binding.SetBindingKey(input.BindingKey);
        binding.SetChannel(input.ChannelType, input.Presentation);
        binding.SetConnectorName(input.ConnectorName ?? (input.ChannelType == BotChannelType.Telegram ? BotConnectorNames.Telegram : null));
        binding.SetExternalBotId(input.ExternalBotId);
        string? webhook = null;
        string? token = null;
        var secretsProvided = input.Secret != null || input.BotToken != null;
        if (secretsProvided)
        {
            var current = BotChannelSecrets.Decrypt(StringEncryption, binding.EncryptedSecretsBlob);
            webhook = input.Secret == null ? current.WebhookSecret : NullIfEmpty(input.Secret);
            token = input.BotToken == null ? current.BotToken : NullIfEmpty(input.BotToken);
            binding.SetEncryptedSecretsBlob(BotChannelSecrets.Encrypt(StringEncryption, webhook, token));
        }

        if (input.IsEnabled)
        {
            binding.Enable();
        }
        else
        {
            binding.Disable();
        }

        await Repository.UpdateAsync(binding, autoSave: true);
        if (!secretsProvided)
        {
            var stored = ReadStoredTelegramSecrets(binding);
            webhook = stored.WebhookSecret;
            token = stored.BotToken;
        }

        var updated = ChatBotApplicationMappers.ToDto(binding);
        ApplyWebhookStatus(updated, await SyncTelegramWebhookAsync(binding, webhook, token, removeWhenDisabled: true));
        return updated;
    }

    [Authorize(ChatBotPermissions.Bindings.Manage)]
    public virtual async Task<BotChannelBindingDto> RegisterWebhookAsync(Guid id)
    {
        await CheckEnabledAsync();
        var binding = await Repository.GetAsync(id);
        var dto = ChatBotApplicationMappers.ToDto(binding);
        if (binding.ChannelType != BotChannelType.Telegram || !binding.IsEnabled)
        {
            return dto;
        }

        var stored = ReadStoredTelegramSecrets(binding);
        ApplyWebhookStatus(dto, await SyncTelegramWebhookAsync(binding, stored.WebhookSecret, stored.BotToken, removeWhenDisabled: false));
        return dto;
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        await CheckEnabledAsync();
        var binding = await Repository.GetAsync(id);
        await RemoveTelegramWebhookAsync(binding);
        await Repository.DeleteAsync(id);
    }

    protected virtual async Task<TelegramWebhookSetupStatus> SyncTelegramWebhookAsync(
        BotChannelBinding binding,
        string? webhookSecret,
        string? botToken,
        bool removeWhenDisabled)
    {
        if (binding.ChannelType != BotChannelType.Telegram || string.IsNullOrWhiteSpace(botToken))
        {
            return TelegramWebhookSetupStatus.NotAttempted;
        }

        var setup = LazyServiceProvider.LazyGetService<ITelegramWebhookSetupService>();
        if (setup == null)
        {
            return binding.IsEnabled
                ? TelegramWebhookSetupStatus.MissingWebhookUrl
                : TelegramWebhookSetupStatus.NotAttempted;
        }

        if (!binding.IsEnabled)
        {
            if (removeWhenDisabled)
            {
                await DeleteWebhookQuietlyAsync(setup, botToken);
            }

            return TelegramWebhookSetupStatus.NotAttempted;
        }

        return await setup.SetWebhookAsync(new TelegramWebhookSetupRequest
        {
            BindingId = binding.Id,
            TenantId = binding.TenantId,
            BotToken = botToken,
            WebhookSecret = webhookSecret ?? string.Empty
        });
    }

    private static void ApplyWebhookStatus(BotChannelBindingDto dto, TelegramWebhookSetupStatus status)
    {
        dto.WebhookUrlMissing = status == TelegramWebhookSetupStatus.MissingWebhookUrl;
        dto.WebhookUrlInvalid = status == TelegramWebhookSetupStatus.InvalidWebhookUrl;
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

        var stored = ReadStoredTelegramSecrets(binding);
        await DeleteWebhookQuietlyAsync(setup, stored.BotToken);
    }

    protected virtual async Task DeleteWebhookQuietlyAsync(ITelegramWebhookSetupService setup, string? botToken)
    {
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
            // The row is already disabled or about to be deleted.
        }
    }

    protected virtual BotChannelSecretPayload ReadStoredTelegramSecrets(BotChannelBinding binding)
    {
        if (binding.ChannelType != BotChannelType.Telegram)
        {
            return new BotChannelSecretPayload();
        }

        try
        {
            return BotChannelSecrets.Decrypt(StringEncryption, binding.EncryptedSecretsBlob);
        }
        catch (Exception)
        {
            return new BotChannelSecretPayload();
        }
    }

    protected virtual async Task EnsureKeyAvailableAsync(string bindingKey, Guid? exceptId)
    {
        var existing = await Repository.FindByBindingKeyAsync(bindingKey.Trim());
        if (existing != null && existing.Id != exceptId)
        {
            throw new BusinessException(ChatBotErrorCodes.DuplicateBindingKey)
                .WithData("BindingKey", bindingKey.Trim());
        }
    }

    protected virtual string? NullIfEmpty(string? value)
    {
        return string.IsNullOrEmpty(value) ? null : value;
    }
}
