using SufiChain.SufiPlatform.SufiCom;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCom.Connections;

/// <summary>
/// Tenant-scoped aggregate root representing one connected Telegram user-account phone number.
/// Multiple connections per tenant are allowed (e.g. Support, Sales, Billing). The
/// Connection <c>Id</c> is the ConnectionId used throughout the Chat connector metadata.
/// TDLib itself runs only on the ForeignHost; this aggregate is the Iran-side system of record.
/// </summary>
public class TelegramConnection : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    /// <summary>E.164 phone number.</summary>
    public virtual string PhoneNumber { get; protected set; } = string.Empty;

    /// <summary>Operator-facing display name.</summary>
    public virtual string DisplayName { get; protected set; } = string.Empty;

    /// <summary>Free-text role label, e.g. Support / Sales / Billing.</summary>
    public virtual string RoleLabel { get; protected set; } = string.Empty;

    public virtual bool IsEnabled { get; protected set; }

    /// <summary>Fallback connection used when starting a new outbound thread with no session.</summary>
    public virtual bool IsDefaultOutbound { get; protected set; }

    public virtual TelegramAuthState AuthState { get; protected set; }

    public virtual DateTime? FloodWaitUntil { get; protected set; }

    /// <summary>True when Telegram has applied PeerFlood/spam restrictions.</summary>
    public virtual bool SpamRestricted { get; protected set; }

    /// <summary>Opaque id the ForeignHost uses to locate its TDLib session directory.</summary>
    public virtual string? ForeignSessionKey { get; protected set; }

    public virtual DateTime? LastHealthAt { get; protected set; }

    public virtual string? LastErrorCode { get; protected set; }

    /// <summary>
    /// Last time the ForeignHost confirmed the local TDLib session directory was wiped on
    /// disconnect/replace-phone. Null until the first verified wipe. (Phase 6 ops field.)
    /// </summary>
    public virtual DateTime? LastWipedAt { get; protected set; }

    protected TelegramConnection()
    {
    }

    public TelegramConnection(
        Guid id,
        Guid? tenantId,
        string phoneNumber,
        string displayName,
        string roleLabel,
        bool isEnabled = true,
        bool isDefaultOutbound = false)
        : base(id)
    {
        TenantId = tenantId;
        PhoneNumber = Truncate(phoneNumber, TelegramConnectionConsts.MaxPhoneNumberLength);
        DisplayName = Truncate(displayName, TelegramConnectionConsts.MaxDisplayNameLength);
        RoleLabel = Truncate(roleLabel, TelegramConnectionConsts.MaxRoleLabelLength);
        IsEnabled = isEnabled;
        IsDefaultOutbound = isDefaultOutbound;
        AuthState = TelegramAuthState.Disconnected;
    }

    public virtual void Relabel(string displayName, string roleLabel)
    {
        DisplayName = Truncate(displayName, TelegramConnectionConsts.MaxDisplayNameLength);
        RoleLabel = Truncate(roleLabel, TelegramConnectionConsts.MaxRoleLabelLength);
    }

    public virtual void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
    }

    public virtual void SetDefaultOutbound(bool isDefault)
    {
        IsDefaultOutbound = isDefault;
    }

    public virtual void PrepareForAuth(string foreignSessionKey)
    {
        AuthState = TelegramAuthState.WaitPhone;
        ForeignSessionKey = Truncate(foreignSessionKey, TelegramConnectionConsts.MaxForeignSessionKeyLength);
        LastErrorCode = null;
    }

    public virtual void MarkWaitCode()
    {
        AuthState = TelegramAuthState.WaitCode;
    }

    public virtual void MarkWaitPassword()
    {
        AuthState = TelegramAuthState.WaitPassword;
    }

    public virtual void MarkReady()
    {
        AuthState = TelegramAuthState.Ready;
        FloodWaitUntil = null;
        SpamRestricted = false;
        LastErrorCode = null;
        LastHealthAt = DateTime.UtcNow;
    }

    public virtual void MarkError(string? errorCode = null, DateTime? floodWaitUntil = null, bool spamRestricted = false)
    {
        AuthState = TelegramAuthState.Error;
        LastErrorCode = Truncate(errorCode, TelegramConnectionConsts.MaxLastErrorCodeLength);
        FloodWaitUntil = floodWaitUntil;
        SpamRestricted = spamRestricted || SpamRestricted;
    }

    public virtual void MarkDisconnected()
    {
        AuthState = TelegramAuthState.Disconnected;
        ForeignSessionKey = null;
        FloodWaitUntil = null;
        SpamRestricted = false;
        LastErrorCode = null;
    }

    /// <summary>
    /// Clears PeerFlood / spam restriction so cold contacts can resume. Admin-only action
    /// (Phase 5); typically called after an operator has confirmed the restriction was lifted
    /// on the Telegram side.
    /// </summary>
    public virtual void ClearSpamRestriction()
    {
        SpamRestricted = false;
    }

    /// <summary>
    /// Records that the ForeignHost verified the local session directory was wiped. Called from
    /// the disconnect flow when the gateway reports <c>SessionWiped = true</c>.
    /// </summary>
    public virtual void RecordSessionWipe(DateTime? wipedAtUtc = null)
    {
        LastWipedAt = DateTime.SpecifyKind(wipedAtUtc ?? DateTime.UtcNow, DateTimeKind.Utc);
    }

    public virtual void RecordHealth()
    {
        LastHealthAt = DateTime.UtcNow;
    }

    public virtual bool CanSend()
    {
        return IsEnabled
            && AuthState == TelegramAuthState.Ready
            && !(FloodWaitUntil.HasValue && FloodWaitUntil.Value > DateTime.UtcNow);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
