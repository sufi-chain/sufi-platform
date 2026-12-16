using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public class Contact : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid? UserIdentityId { get; protected set; }

    public string DisplayName { get; protected set; } = string.Empty;
    public string? FirstName { get; protected set; }
    public string? Surname { get; protected set; }
    public string? Email { get; protected set; }
    public string? PhoneNumber { get; protected set; }

    /// <summary>Telegram user id for this contact. Null until a Telegram sender is linked.</summary>
    public string? TelegramUserId { get; protected set; }

    public double? Latitude { get; protected set; }
    public double? Longitude { get; protected set; }
    public string? LocationLabel { get; protected set; }

    public string? InvitationToken { get; protected set; }
    public Guid? InvitationShortLinkId { get; protected set; }
    public string? InvitationShortUrl { get; protected set; }
    public DateTime? InvitationSentAt { get; protected set; }
    public DateTime? InvitationExpiresAt { get; protected set; }
    public DateTime? InvitationRevokedAt { get; protected set; }

    public DateTime? OnboardedAt { get; protected set; }

    protected Contact() { }

    public Contact(
        Guid id,
        Guid? tenantId,
        string displayName,
        string? firstName = null,
        string? surname = null,
        string? email = null,
        string? phoneNumber = null,
        Guid? userIdentityId = null)
        : base(id)
    {
        TenantId = tenantId;
        SetNames(displayName, firstName, surname);
        Email = TrimOrNull(email);
        PhoneNumber = TrimOrNull(phoneNumber);
        UserIdentityId = userIdentityId;
    }

    public virtual void SetNames(string displayName, string? firstName, string? surname)
    {
        DisplayName = Check.NotNullOrWhiteSpace(
            displayName?.Trim(),
            nameof(displayName),
            maxLength: ContactsConsts.MaxDisplayNameLength);
        FirstName = TrimOrNull(firstName);
        Surname = TrimOrNull(surname);
    }

    public virtual void SetContactInfo(string? email, string? phoneNumber)
    {
        Email = TrimOrNull(email);
        PhoneNumber = TrimOrNull(phoneNumber);
    }

    public virtual void SetTelegramUserId(string? telegramUserId)
    {
        if (string.IsNullOrWhiteSpace(telegramUserId))
        {
            TelegramUserId = null;
            return;
        }

        TelegramUserId = Check.Length(telegramUserId.Trim(), nameof(telegramUserId), maxLength: ContactsConsts.MaxTelegramUserIdLength);
    }

    public virtual void SetLocation(double? latitude, double? longitude, string? locationLabel)
    {
        Latitude = latitude;
        Longitude = longitude;
        var label = TrimOrNull(locationLabel);
        LocationLabel = label == null
            ? null
            : Check.Length(label, nameof(locationLabel), ContactsConsts.MaxLocationLabelLength);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public virtual void SetInvitation(
        string token,
        Guid shortLinkId,
        string shortUrl,
        DateTime expiresAt)
    {
        InvitationToken = Check.NotNullOrWhiteSpace(token, nameof(token), maxLength: ContactsConsts.MaxInvitationTokenLength);
        InvitationShortLinkId = shortLinkId;
        InvitationShortUrl = Check.Length(shortUrl, nameof(shortUrl), ContactsConsts.MaxShortUrlLength);
        InvitationExpiresAt = expiresAt;
        // HDL-19: a new token must be usable. Revoke left InvitationRevokedAt set, so resend links stayed invalid.
        InvitationRevokedAt = null;
        InvitationSentAt = null;
    }

    public virtual void MarkInvitationSent(DateTime sentAt)
    {
        InvitationSentAt = sentAt;
    }

    public virtual void LinkUser(Guid userIdentityId)
    {
        UserIdentityId = userIdentityId;
    }

    public virtual void MarkOnboarded(DateTime onboardedAt)
    {
        OnboardedAt = onboardedAt;
    }

    public virtual void RevokeInvitation(DateTime revokedAt)
    {
        InvitationRevokedAt = revokedAt;
    }

    public virtual bool IsInvitationActive(DateTime now)
    {
        return InvitationToken != null
            && InvitationRevokedAt == null
            && (InvitationExpiresAt == null || InvitationExpiresAt > now);
    }
}
