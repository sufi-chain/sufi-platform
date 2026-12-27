using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.ShortLinks;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Volo.Abp.Validation;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Features;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;

/// <summary>
/// Manages CRM contacts with manual entity/DTO mapping, invitation dispatch,
/// and CSV import. No Mapperly/AutoMapper profile is required.
/// </summary>
[Authorize(ContactsPermissions.Contacts.Default)]
public class ContactAppService : SufiApplicationService, IContactAppService
{
    protected IContactRepository ContactRepository { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected IShortUrlAppService ShortUrls { get; }
    protected IShortLinkPublicOriginResolver PublicOrigins { get; }
    protected ILiveChatInboxAppService LiveChatInboxes { get; }

    public ContactAppService(
        IContactRepository contactRepository,
        IDistributedEventBus distributedEventBus,
        IShortUrlAppService shortUrls,
        IShortLinkPublicOriginResolver publicOrigins,
        ILiveChatInboxAppService liveChatInboxes)
    {
        ContactRepository = contactRepository;
        DistributedEventBus = distributedEventBus;
        ShortUrls = shortUrls;
        PublicOrigins = publicOrigins;
        LiveChatInboxes = liveChatInboxes;
        LocalizationResource = typeof(ContactsResource);
    }

    public virtual async Task<ContactDto> GetAsync(Guid id)
    {
        var contact = await ContactRepository.GetAsync(id);
        return MapToDto(contact);
    }

    public virtual async Task<PagedResultDto<ContactDto>> GetListAsync(GetContactsInput input)
    {
        var query = await ContactRepository.GetQueryableAsync();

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
            var now = Clock.Now;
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

        var totalCount = await AsyncExecuter.CountAsync(query);
        query = ApplySorting(query, input.Sorting);
        query = query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount);

        var contacts = await AsyncExecuter.ToListAsync(query);
        return new PagedResultDto<ContactDto>(
            totalCount,
            contacts.Select(MapToDto).ToList());
    }

    [Authorize(ContactsPermissions.Contacts.Create)]
    public virtual async Task<ContactDto> CreateAsync(CreateUpdateContactDto input)
    {
        EnsureDisplayName(input);
        EnsureContactChannels(input);
        await AssertNotOverContactLimitAsync();
        var contact = MapToEntity(input, GuidGenerator.Create(), CurrentTenant.Id);
        await ContactRepository.InsertAsync(contact, autoSave: true);
        return MapToDto(contact);
    }

    protected virtual async Task AssertNotOverContactLimitAsync()
    {
        var limit = await GetFeatureIntAsync(SufiCrmFeatures.MaxContacts);
        if (limit <= 0)
        {
            return;
        }

        var query = await ContactRepository.GetQueryableAsync();
        var current = await AsyncExecuter.CountAsync(query);
        if (current >= limit)
        {
            throw new BusinessException("SufiCRM:MaxContactsReached")
                .WithData("Limit", limit);
        }
    }

    protected virtual async Task<int> GetFeatureIntAsync(string name)
    {
        var raw = await FeatureChecker.GetOrNullAsync(name);
        return int.TryParse(raw, out var value) ? value : 0;
    }

    [Authorize(ContactsPermissions.Contacts.Edit)]
    public virtual async Task<ContactDto> UpdateAsync(Guid id, CreateUpdateContactDto input)
    {
        EnsureDisplayName(input);
        EnsureContactChannels(input);
        var contact = await ContactRepository.GetAsync(id);
        contact.SetNames(input.DisplayName, input.FirstName, input.Surname);
        contact.SetContactInfo(input.Email, input.PhoneNumber);
        contact.SetLocation(input.Latitude, input.Longitude, input.LocationLabel);
        await ContactRepository.UpdateAsync(contact, autoSave: true);
        return MapToDto(contact);
    }

    [Authorize(ContactsPermissions.Contacts.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await ContactRepository.DeleteAsync(id);
    }

    [Authorize(ContactsPermissions.Contacts.SendInvitation)]
    public virtual async Task SendInvitationAsync(Guid id)
    {
        var contact = await ContactRepository.GetAsync(id);

        //if (!await SettingProvider.IsTrueAsync(ContactsSettingNames.Invitation.Enabled))
        //{
        //    throw new BusinessException(ContactsErrorCodes.Namespace + ":InvitationDisabled");
        //}

        if (string.IsNullOrWhiteSpace(contact.Email) && string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            throw new BusinessException(ContactsErrorCodes.PhoneNumberRequired);
        }

        var token = GenerateInvitationToken();
        var expirationDays = await SettingProvider.GetAsync<int>(ContactsSettingNames.Invitation.ExpirationDays,
          defaultValue: ContactsConsts.DefaultInvitationExpirationDays);
        var expiresAt = Clock.Now.AddDays(expirationDays);

        var embedToken = await ResolveInvitationEmbedTokenAsync();
        var acceptTemplate = await ResolveInvitationAcceptUrlTemplateAsync();
        var destinationUrl = InvitationDestinationUrls.ToAbsolute(
            BuildInvitationDestinationUrl(acceptTemplate, embedToken, token),
            await PublicOrigins.GetOriginAsync());

        var shortUrl = await ShortUrls.CreateAsync(new CreateShortUrlDto
        {
            DestinationUrl = destinationUrl,
            ExpiresAt = expiresAt,
            Description = $"Contact invitation: {contact.DisplayName}",
            CreatedByModule = ContactsConsts.ShortLinkCreatedByModule,
            ExtraProperties =
            {
                ["ContactId"] = contact.Id,
                ["InvitationToken"] = token,
                ["FirstName"] = (object?)contact.FirstName ?? string.Empty,
                ["Surname"] = (object?)contact.Surname ?? string.Empty,
                ["DisplayName"] = (object?)contact.DisplayName ?? string.Empty
            }
        });

        contact.SetInvitation(token, shortUrl.Id, shortUrl.FullShortUrl, expiresAt);
        await ContactRepository.UpdateAsync(contact);

        var invitationUrl = shortUrl.FullShortUrl;

        await DistributedEventBus.PublishAsync(new ContactInvitationRequestedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = contact.TenantId,
            OccurredAt = Clock.Now,
            ContactId = contact.Id,
            InvitationToken = token,
            InvitationUrl = invitationUrl,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber,
            FirstName = InvitationGreeting.Resolve(contact.FirstName, contact.Surname, contact.DisplayName),
            Surname = contact.Surname
        });
    }

    [Authorize(ContactsPermissions.Contacts.SendInvitation)]
    public virtual async Task RevokeInvitationAsync(Guid id)
    {
        var contact = await ContactRepository.GetAsync(id);
        contact.RevokeInvitation(Clock.Now);
        await ContactRepository.UpdateAsync(contact);
    }

    [Authorize(ContactsPermissions.Contacts.SendInvitation)]
    public virtual async Task ResendInvitationAsync(Guid id)
    {
        var contact = await ContactRepository.GetAsync(id);
        if (contact.IsInvitationActive(Clock.Now))
        {
            contact.RevokeInvitation(Clock.Now);
            await ContactRepository.UpdateAsync(contact);
        }

        await SendInvitationAsync(id);
    }

    [Authorize(ContactsPermissions.Contacts.Import)]
    public virtual async Task<ContactImportResultDto> ImportAsync(string csvContent)
    {
        if (ContactCsv.ExceedsSize(csvContent))
        {
            var message = L["ContactImportFileTooLarge", ContactsConsts.MaxImportFileSizeLabel].Value;
            throw new AbpValidationException(message, new List<ValidationResult>
            {
                new(message, new[] { "csvContent" })
            });
        }

        var result = new ContactImportResultDto();
        IReadOnlyList<ContactCsvLine> lines;
        try
        {
            lines = ContactCsv.Parse(csvContent);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Contact CSV could not be parsed.");
            result.Errors.Add(L["ContactImportCouldNotRead"]);
            return result;
        }

        foreach (var line in lines)
        {
            result.TotalCount++;
            if (line.MissingDisplayName)
            {
                result.SkippedCount++;
                result.Errors.Add(L["ContactImportRowMissingName", line.LineNumber]);
                continue;
            }

            try
            {
                var contact = new Contact(
                    GuidGenerator.Create(),
                    CurrentTenant.Id,
                    line.DisplayName,
                    line.FirstName,
                    line.Surname,
                    line.Email,
                    line.PhoneNumber);

                contact.SetLocation(TryParseDouble(line.Latitude), TryParseDouble(line.Longitude), line.LocationLabel);
                await ContactRepository.InsertAsync(contact);
                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.SkippedCount++;
                Logger.LogWarning(ex, "Contact import row {Row} failed.", line.LineNumber);
                result.Errors.Add(L["ContactImportRowFailed", line.LineNumber]);
            }
        }

        return result;
    }

    /// <summary>
    /// Trims the input and rejects a missing display name with a localized validation error.
    /// </summary>
    public static void EnsureDisplayName(CreateUpdateContactDto input, string localizedRequiredMessage)
    {
        if (ContactInput.TryNormalize(input))
        {
            return;
        }

        throw new AbpValidationException(localizedRequiredMessage, new List<ValidationResult>
        {
            new(localizedRequiredMessage, new[] { nameof(CreateUpdateContactDto.DisplayName) })
        });
    }

    private void EnsureDisplayName(CreateUpdateContactDto input)
    {
        EnsureDisplayName(input, L["DisplayNameRequired"].Value);
    }

    public static void EnsureContactChannels(
        CreateUpdateContactDto input,
        string invalidEmail,
        string invalidPhone)
    {
        if (!ContactInput.IsEmail(input.Email))
        {
            throw new AbpValidationException(invalidEmail, new List<ValidationResult>
            {
                new(invalidEmail, new[] { nameof(CreateUpdateContactDto.Email) })
            });
        }

        if (!ContactInput.IsPhone(input.PhoneNumber))
        {
            throw new AbpValidationException(invalidPhone, new List<ValidationResult>
            {
                new(invalidPhone, new[] { nameof(CreateUpdateContactDto.PhoneNumber) })
            });
        }
    }

    private void EnsureContactChannels(CreateUpdateContactDto input)
    {
        EnsureContactChannels(input, L["InvalidEmail"].Value, L["InvalidPhone"].Value);
    }

   protected virtual ContactDto MapToDto(Contact contact)
   {
       return new ContactDto
       {
           Id = contact.Id,
           UserIdentityId = contact.UserIdentityId,
           DisplayName = contact.DisplayName,
           FirstName = contact.FirstName,
           Surname = contact.Surname,
           Email = contact.Email,
           PhoneNumber = contact.PhoneNumber,
           Latitude = contact.Latitude,
           Longitude = contact.Longitude,
           LocationLabel = contact.LocationLabel,
           InvitationToken = contact.InvitationToken,
           InvitationShortUrl = contact.InvitationShortUrl,
           InvitationSentAt = contact.InvitationSentAt,
           InvitationExpiresAt = contact.InvitationExpiresAt,
           InvitationRevokedAt = contact.InvitationRevokedAt,
           IsInvitationActive = contact.IsInvitationActive(Clock.Now),
           OnboardedAt = contact.OnboardedAt,
           CreationTime = contact.CreationTime,
           CreatorId = contact.CreatorId,
           LastModificationTime = contact.LastModificationTime,
            LastModifierId = contact.LastModifierId
       };
   }

    protected virtual Contact MapToEntity(CreateUpdateContactDto input, Guid id, Guid? tenantId)
    {
        var contact = new Contact(
            id,
            tenantId,
            input.DisplayName,
            input.FirstName,
            input.Surname,
            input.Email,
            input.PhoneNumber);

        contact.SetLocation(input.Latitude, input.Longitude, input.LocationLabel);
        return contact;
    }

    protected virtual IQueryable<Contact> ApplySorting(IQueryable<Contact> query, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderByDescending(x => x.CreationTime);
        }

        var parts = sorting.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        IOrderedQueryable<Contact>? ordered = null;

        foreach (var part in parts)
        {
            var (field, descending) = ParseSort(part);
            ordered = ordered == null
                ? ApplyOrder(query, field, descending, false)
                : ApplyOrder(ordered, field, descending, true);
        }

        return ordered ?? query.OrderByDescending(x => x.CreationTime);
    }

    protected static string GenerateInvitationToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static (string Field, bool Descending) ParseSort(string part)
    {
        var span = part.AsSpan().Trim();
        if (span.EndsWith(" DESC", StringComparison.OrdinalIgnoreCase))
        {
            return (span[..^5].Trim().ToString(), true);
        }

        if (span.EndsWith(" ASC", StringComparison.OrdinalIgnoreCase))
        {
            return (span[..^4].Trim().ToString(), false);
        }

        return (part.Trim(), false);
    }

    private static IOrderedQueryable<Contact> ApplyOrder(
        IQueryable<Contact> source, string field, bool descending, bool alreadyOrdered)
    {
        var ascending = !descending;
        return field switch
        {
            nameof(Contact.DisplayName) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.DisplayName) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.DisplayName))
                : (descending ? source.OrderByDescending(x => x.DisplayName) : source.OrderBy(x => x.DisplayName)),
            nameof(Contact.FirstName) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.FirstName) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.FirstName))
                : (descending ? source.OrderByDescending(x => x.FirstName) : source.OrderBy(x => x.FirstName)),
            nameof(Contact.Surname) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.Surname) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.Surname))
                : (descending ? source.OrderByDescending(x => x.Surname) : source.OrderBy(x => x.Surname)),
            nameof(Contact.Email) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.Email) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.Email))
                : (descending ? source.OrderByDescending(x => x.Email) : source.OrderBy(x => x.Email)),
            nameof(Contact.PhoneNumber) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.PhoneNumber) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.PhoneNumber))
                : (descending ? source.OrderByDescending(x => x.PhoneNumber) : source.OrderBy(x => x.PhoneNumber)),
            nameof(Contact.CreationTime) => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.CreationTime) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.CreationTime))
                : (descending ? source.OrderByDescending(x => x.CreationTime) : source.OrderBy(x => x.CreationTime)),
            _ => alreadyOrdered
                ? (descending ? ((IOrderedQueryable<Contact>)source).ThenByDescending(x => x.CreationTime) : ((IOrderedQueryable<Contact>)source).ThenBy(x => x.CreationTime))
                : (source.OrderByDescending(x => x.CreationTime))
        };
    }

    private static double? TryParseDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return double.TryParse(value.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    protected virtual async Task<string> ResolveInvitationEmbedTokenAsync()
    {
        var inboxIdValue = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.LiveChatInboxId);
        if (!Guid.TryParse(inboxIdValue, out var inboxId) || inboxId == Guid.Empty)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        LiveChatInboxConfigDto inbox;
        try
        {
            inbox = await LiveChatInboxes.GetAsync(inboxId);
        }
        catch (EntityNotFoundException)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        if (string.IsNullOrWhiteSpace(inbox.EmbedToken))
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        return inbox.EmbedToken;
    }

    protected virtual async Task<string> ResolveInvitationAcceptUrlTemplateAsync()
    {
        var configuredTemplate = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.AcceptUrlTemplate);
        if (IsLegacyOnboardingAcceptUrlTemplate(configuredTemplate))
        {
            return GetDefaultInvitationAcceptUrlTemplate();
        }

        return string.IsNullOrWhiteSpace(configuredTemplate)
            ? GetDefaultInvitationAcceptUrlTemplate()
            : configuredTemplate.Trim();
    }

    protected virtual string BuildInvitationDestinationUrl(string acceptTemplate, string embedToken, string invitationToken)
    {
        return acceptTemplate
            .Replace("{EmbedToken}", Uri.EscapeDataString(embedToken), StringComparison.OrdinalIgnoreCase)
            .Replace("{InvitationToken}", Uri.EscapeDataString(invitationToken), StringComparison.OrdinalIgnoreCase);
    }

    protected virtual bool IsLegacyOnboardingAcceptUrlTemplate(string? acceptTemplate)
    {
        return !string.IsNullOrWhiteSpace(acceptTemplate) &&
               acceptTemplate.Contains("/onboarding/c", StringComparison.OrdinalIgnoreCase);
    }

    protected virtual string GetDefaultInvitationAcceptUrlTemplate()
    {
        return "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}";
    }
}
