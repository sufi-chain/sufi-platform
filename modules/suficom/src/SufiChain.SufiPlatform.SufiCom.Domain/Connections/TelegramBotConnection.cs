using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// One Telegram bot bound to at most one channel. The token and webhook secret are stored only
/// as the encrypted blob. This aggregate never keeps the plaintext token.
/// </summary>
public class TelegramBotConnection : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string DisplayName { get; protected set; } = string.Empty;

    /// <summary>Ciphertext from <see cref="TelegramBotSecrets.Pack"/>. Not the bot token.</summary>
    public virtual string EncryptedSecrets { get; protected set; } = string.Empty;

    public virtual string? BotUsername { get; protected set; }

    /// <summary>Off until an admin enables the bot.</summary>
    public virtual bool IsEnabled { get; protected set; }

    protected TelegramBotConnection()
    {
    }

    public TelegramBotConnection(Guid id, Guid? tenantId, string displayName, string encryptedSecrets)
        : base(id)
    {
        TenantId = tenantId;
        SetDisplayName(displayName);
        SetEncryptedSecrets(encryptedSecrets);
        IsEnabled = false;
    }

    public virtual void SetDisplayName(string displayName)
    {
        DisplayName = Check.NotNullOrWhiteSpace(displayName, nameof(displayName), TelegramBotConnectionConsts.MaxDisplayNameLength).Trim();
    }

    public virtual void SetEncryptedSecrets(string encryptedSecrets)
    {
        EncryptedSecrets = Check.NotNullOrWhiteSpace(encryptedSecrets, nameof(encryptedSecrets));
    }

    public virtual void SetBotUsername(string? botUsername)
    {
        BotUsername = string.IsNullOrWhiteSpace(botUsername)
            ? null
            : Check.Length(botUsername.Trim().TrimStart('@'), nameof(botUsername), TelegramBotConnectionConsts.MaxBotUsernameLength);
    }

    public virtual void Enable()
    {
        IsEnabled = true;
    }

    public virtual void Disable()
    {
        IsEnabled = false;
    }
}
