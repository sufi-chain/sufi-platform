using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;

public class BotChannelBinding : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid BotDefinitionId { get; protected set; }

    public virtual BotChannelType ChannelType { get; protected set; }

    public virtual BotPresentation Presentation { get; protected set; }

    public virtual string BindingKey { get; protected set; } = string.Empty;

    public virtual string? ConnectorName { get; protected set; }

    public virtual string? ExternalBotId { get; protected set; }

    public virtual string? EncryptedSecretsBlob { get; protected set; }

    public virtual bool IsEnabled { get; protected set; }

    protected BotChannelBinding()
    {
    }

    public BotChannelBinding(
        Guid id,
        Guid? tenantId,
        Guid botDefinitionId,
        BotChannelType channelType,
        BotPresentation presentation,
        string bindingKey)
        : base(id)
    {
        TenantId = tenantId;
        BotDefinitionId = botDefinitionId;
        ChannelType = channelType;
        Presentation = presentation;
        SetBindingKey(bindingKey);
        IsEnabled = true;
    }

    public virtual void SetChannel(BotChannelType channelType, BotPresentation presentation)
    {
        ChannelType = channelType;
        Presentation = presentation;
    }

    public virtual void SetBindingKey(string bindingKey)
    {
        RejectIfTooLong(bindingKey, ChatBotConsts.MaxBindingKeyLength, nameof(bindingKey));
        BindingKey = Check.NotNullOrWhiteSpace(bindingKey, nameof(bindingKey), ChatBotConsts.MaxBindingKeyLength).Trim();
    }

    public virtual void SetConnectorName(string? connectorName)
    {
        RejectIfTooLong(connectorName, ChatBotConsts.MaxConnectorNameLength, nameof(connectorName));
        ConnectorName = connectorName.IsNullOrWhiteSpace()
            ? null
            : Check.Length(connectorName.Trim(), nameof(connectorName), ChatBotConsts.MaxConnectorNameLength);
    }

    public virtual void SetExternalBotId(string? externalBotId)
    {
        RejectIfTooLong(externalBotId, ChatBotConsts.MaxExternalBotIdLength, nameof(externalBotId));
        ExternalBotId = externalBotId.IsNullOrWhiteSpace()
            ? null
            : Check.Length(externalBotId.Trim(), nameof(externalBotId), ChatBotConsts.MaxExternalBotIdLength);
    }

    public virtual void SetEncryptedSecretsBlob(string? encryptedSecretsBlob)
    {
        RejectIfTooLong(encryptedSecretsBlob, ChatBotConsts.MaxSecretLength, nameof(encryptedSecretsBlob));
        EncryptedSecretsBlob = encryptedSecretsBlob.IsNullOrWhiteSpace()
            ? null
            : Check.Length(encryptedSecretsBlob, nameof(encryptedSecretsBlob), ChatBotConsts.MaxSecretLength);
    }

    public virtual void Enable()
    {
        IsEnabled = true;
    }

    public virtual void Disable()
    {
        IsEnabled = false;
    }

    private static void RejectIfTooLong(string? value, int max, string name)
    {
        if (value != null && value.Trim().Length > max)
        {
            throw new BusinessException(ChatBotErrorCodes.BindingValueTooLong)
                .WithData("Name", name)
                .WithData("Max", max);
        }
    }

    public virtual void EnsureEnabled()
    {
        if (!IsEnabled)
        {
            throw new BusinessException(ChatBotErrorCodes.BindingDisabled);
        }
    }
}
