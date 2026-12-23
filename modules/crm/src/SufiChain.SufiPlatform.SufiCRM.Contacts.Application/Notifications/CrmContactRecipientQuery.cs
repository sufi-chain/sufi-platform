using System;
using System.Linq;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCom.Notifications;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Notifications;

/// <summary>
/// Contact filters and the composer row shape. Kept separate so tests do not need a database.
/// </summary>
public static class CrmContactRecipientQuery
{
    public static IQueryable<Contact> Apply(IQueryable<Contact> query, NotificationRecipientSearchInput input)
    {
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where(x =>
                x.DisplayName.Contains(keyword) ||
                (x.FirstName != null && x.FirstName.Contains(keyword)) ||
                (x.Surname != null && x.Surname.Contains(keyword)) ||
                (x.Email != null && x.Email.Contains(keyword)) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(keyword)));
        }

        if (input.HasInvitation.HasValue)
        {
            var now = DateTime.UtcNow;
            query = input.HasInvitation.Value
                ? query.Where(x =>
                    x.InvitationToken != null &&
                    x.InvitationRevokedAt == null &&
                    (x.InvitationExpiresAt == null || x.InvitationExpiresAt > now))
                : query.Where(x =>
                    x.InvitationToken == null ||
                    x.InvitationRevokedAt != null ||
                    (x.InvitationExpiresAt != null && x.InvitationExpiresAt <= now));
        }

        if (input.IsOnboarded.HasValue)
        {
            query = input.IsOnboarded.Value
                ? query.Where(x => x.OnboardedAt != null)
                : query.Where(x => x.OnboardedAt == null);
        }

        return query;
    }

    public static NotificationRecipientHit ToHit(Contact contact)
    {
        return new NotificationRecipientHit
        {
            ContactId = contact.Id,
            UserId = contact.UserIdentityId,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber,
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            Surname = contact.Surname,
            TelegramUserId = contact.TelegramUserId
        };
    }
}
