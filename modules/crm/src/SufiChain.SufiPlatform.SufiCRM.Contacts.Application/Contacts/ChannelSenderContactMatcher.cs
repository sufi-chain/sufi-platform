using SufiChain.SufiPlatform.SufiCRM.Contacts.Features;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

public class ChannelSenderContactMatcher : IChannelSenderContactMatcher, ITransientDependency
{
    public const string TelegramPlaceholderVisitorId = "telegram";

    private readonly IContactRepository _contacts;
    private readonly IFeatureChecker _features;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IDistributedEventBus _distributedEventBus;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public ChannelSenderContactMatcher(
        IContactRepository contacts,
        IFeatureChecker features,
        IGuidGenerator guidGenerator,
        IDistributedEventBus distributedEventBus,
        ICurrentTenant currentTenant,
        IClock clock)
    {
        _contacts = contacts;
        _features = features;
        _guidGenerator = guidGenerator;
        _distributedEventBus = distributedEventBus;
        _currentTenant = currentTenant;
        _clock = clock;
    }

    public virtual async Task<ChannelSenderContactDto?> MatchOrCreateAsync(
        MatchChannelSenderContactInput input,
        CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(input.Email);
        var telegramUserId = NormalizeTelegramUserId(input.TelegramUserId);
        if (email == null && telegramUserId == null)
        {
            return null;
        }

        if (!await _features.IsEnabledAsync(SufiCrmFeatures.ChannelSenderMatch))
        {
            return null;
        }

        var existing = await FindExistingAsync(email, telegramUserId, cancellationToken);
        if (existing != null)
        {
            if (email != null)
            {
                await RememberTelegramUserIdAsync(existing, telegramUserId, cancellationToken);
            }

            return Map(existing, created: false);
        }

        if (!await HasRoomForAnotherContactAsync(cancellationToken))
        {
            return null;
        }

        var contact = new Contact(
            _guidGenerator.Create(),
            _currentTenant.Id,
            ResolveDisplayName(input.DisplayName, email, telegramUserId),
            email: email);
        if (telegramUserId != null)
        {
            contact.SetTelegramUserId(telegramUserId);
        }

        try
        {
            await _contacts.InsertAsync(contact, autoSave: true, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var raced = await FindExistingAsync(email, telegramUserId, cancellationToken)
                ?? (telegramUserId == null ? null : await _contacts.FindByTelegramUserIdAsync(telegramUserId, cancellationToken));
            if (raced == null)
            {
                throw;
            }

            if (email != null)
            {
                await RememberTelegramUserIdAsync(raced, telegramUserId, cancellationToken);
            }

            return Map(raced, created: false);
        }

        await _distributedEventBus.PublishAsync(new ContactCreatedEto
        {
            Id = _guidGenerator.Create(),
            TenantId = contact.TenantId,
            OccurredAt = _clock.Now,
            ContactId = contact.Id,
            DisplayName = contact.DisplayName,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber
        });

        return Map(contact, created: true);
    }

    public virtual async Task<IReadOnlyList<ChannelSenderContactDto>> GetManyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<ChannelSenderContactDto>();
        }

        var distinct = ids.Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinct.Count == 0)
        {
            return Array.Empty<ChannelSenderContactDto>();
        }

        var contacts = await _contacts.GetListAsync(contact => distinct.Contains(contact.Id), cancellationToken: cancellationToken);
        return contacts.Select(contact => Map(contact, created: false)).ToList();
    }

    protected virtual async Task<Contact?> FindExistingAsync(
        string? email,
        string? telegramUserId,
        CancellationToken cancellationToken)
    {
        if (email != null)
        {
            var byEmail = await _contacts.FindByEmailAsync(email, cancellationToken);
            if (byEmail != null)
            {
                return byEmail;
            }
        }

        if (telegramUserId != null)
        {
            return await _contacts.FindByTelegramUserIdAsync(telegramUserId, cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// An email match keeps the Telegram user id when the contact does not already have one.
    /// A different stored id is left as it is. A unique-index clash keeps the email match.
    /// </summary>
    protected virtual async Task RememberTelegramUserIdAsync(
        Contact contact,
        string? telegramUserId,
        CancellationToken cancellationToken)
    {
        if (telegramUserId == null
            || string.Equals(contact.TelegramUserId, telegramUserId, StringComparison.Ordinal)
            || !string.IsNullOrEmpty(contact.TelegramUserId))
        {
            return;
        }

        contact.SetTelegramUserId(telegramUserId);
        try
        {
            await _contacts.UpdateAsync(contact, autoSave: true, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var owner = await _contacts.FindByTelegramUserIdAsync(telegramUserId, cancellationToken);
            contact.SetTelegramUserId(null);
            if (owner != null && owner.Id != contact.Id)
            {
                return;
            }

            throw;
        }
    }

    protected virtual async Task<bool> HasRoomForAnotherContactAsync(CancellationToken cancellationToken)
    {
        var raw = await _features.GetOrNullAsync(SufiCrmFeatures.MaxContacts);
        if (!int.TryParse(raw, out var limit) || limit <= 0)
        {
            return true;
        }

        var current = await _contacts.GetCountAsync(cancellationToken);
        return current < limit;
    }

    protected virtual string ResolveDisplayName(string? displayName, string? email, string? telegramUserId)
    {
        var name = !string.IsNullOrWhiteSpace(displayName)
            ? displayName.Trim()
            : email ?? telegramUserId ?? string.Empty;
        if (name.Length > ContactsConsts.MaxDisplayNameLength)
        {
            name = name.Substring(0, ContactsConsts.MaxDisplayNameLength);
        }

        return name;
    }

    protected virtual string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim();
        return trimmed.Length > ContactsConsts.MaxEmailLength ? null : trimmed;
    }

    protected virtual string? NormalizeTelegramUserId(string? telegramUserId)
    {
        if (string.IsNullOrWhiteSpace(telegramUserId))
        {
            return null;
        }

        var trimmed = telegramUserId.Trim();
        if (trimmed.Length > ContactsConsts.MaxTelegramUserIdLength)
        {
            return null;
        }

        if (string.Equals(trimmed, TelegramPlaceholderVisitorId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return trimmed;
    }

    private static ChannelSenderContactDto Map(Contact contact, bool created)
    {
        return new ChannelSenderContactDto
        {
            Id = contact.Id,
            DisplayName = contact.DisplayName,
            Email = contact.Email,
            TelegramUserId = contact.TelegramUserId,
            Created = created
        };
    }
}
