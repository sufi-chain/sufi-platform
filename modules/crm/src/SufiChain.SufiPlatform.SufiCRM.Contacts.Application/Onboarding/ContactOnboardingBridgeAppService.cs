using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.ShortLinks;
using IdentityUserData = SufiChain.SufiPlatform.Identity.UserData;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

public class ContactOnboardingBridgeAppService : SufiApplicationService,
    IContactOnboardingBridgeAppService,
    ILiveChatCrmInvitationBridgeAppService
{
    protected IContactOnboardingService Onboarding { get; }
    protected IContactRepository ContactRepository { get; }
    protected IIdentityUserAppService IdentityUserAppService { get; }
    protected IIdentityUserIntegrationService IdentityUserIntegrationService { get; }
    protected IOnboardingCredentialGenerator CredentialGenerator { get; }
    protected IShortUrlAppService ShortUrls { get; }
    protected IShortLinkPublicOriginResolver PublicOrigins { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected ILiveChatInboxAppService LiveChatInboxes { get; }

    public ContactOnboardingBridgeAppService(
        IContactOnboardingService onboarding,
        IContactRepository contactRepository,
        IIdentityUserAppService identityUserAppService,
        IIdentityUserIntegrationService identityUserIntegrationService,
        IOnboardingCredentialGenerator credentialGenerator,
        IShortUrlAppService shortUrls,
        IShortLinkPublicOriginResolver publicOrigins,
        IDistributedEventBus distributedEventBus,
        ILiveChatInboxAppService liveChatInboxes)
    {
        Onboarding = onboarding;
        ContactRepository = contactRepository;
        IdentityUserAppService = identityUserAppService;
        IdentityUserIntegrationService = identityUserIntegrationService;
        CredentialGenerator = credentialGenerator;
        ShortUrls = shortUrls;
        PublicOrigins = publicOrigins;
        DistributedEventBus = distributedEventBus;
        LiveChatInboxes = liveChatInboxes;
        LocalizationResource = typeof(ContactsResource);
    }

    [AllowAnonymous]
    public virtual async Task<ContactOnboardingBridgeContextDto> ValidateInvitationAsync(string invitationToken)
    {
        return MapToContactDto(await ResolveInvitationContextAsync(invitationToken));
    }

    [AllowAnonymous]
    async Task<LiveChatCrmInvitationContextDto> ILiveChatCrmInvitationBridgeAppService.ValidateInvitationAsync(
        string invitationToken)
        => await ResolveInvitationContextAsync(invitationToken);

    [AllowAnonymous]
    public virtual async Task<LiveChatCrmInvitationContextDto> CreateVisitorContactAsync(
        CreateLiveChatVisitorContactInput input)
    {
        Check.NotNull(input, nameof(input));
        var firstName = Check.NotNullOrWhiteSpace(input.FirstName, nameof(input.FirstName)).Trim();
        var surname = Check.NotNullOrWhiteSpace(input.Surname, nameof(input.Surname)).Trim();
        var phone = NormalizePhone(Check.NotNullOrWhiteSpace(input.PhoneNumber, nameof(input.PhoneNumber)));

        var displayName = $"{firstName} {surname}".Trim();
        var existingUser = await FindExistingIdentityUserByPhoneAsync(phone);
        var existing = await FindExistingContactByPhoneAsync(phone);

        if (existing == null && existingUser != null)
        {
            existing = await ContactRepository.FindByUserIdentityIdAsync(existingUser.Id);
        }

        Contact contact;
        if (existing != null)
        {
            existing.SetNames(displayName, firstName, surname);
            existing.SetContactInfo(existing.Email, phone);

            if (existingUser != null &&
                (!existing.UserIdentityId.HasValue || existing.UserIdentityId == Guid.Empty))
            {
                existing.LinkUser(existingUser.Id);
                if (!existing.OnboardedAt.HasValue)
                {
                    existing.MarkOnboarded(Clock.Now);
                }
            }

            contact = await ContactRepository.UpdateAsync(existing, autoSave: true);
        }
        else if (existingUser != null)
        {
            contact = new Contact(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                displayName,
                firstName,
                surname,
                email: existingUser.Email,
                phoneNumber: phone,
                userIdentityId: existingUser.Id);
            contact.MarkOnboarded(Clock.Now);
            contact = await ContactRepository.InsertAsync(contact, autoSave: true);
        }
        else
        {
            contact = new Contact(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                displayName,
                firstName,
                surname,
                email: null,
                phoneNumber: phone);
            contact = await ContactRepository.InsertAsync(contact, autoSave: true);
        }

        var category = contact.UserIdentityId.HasValue && contact.UserIdentityId != Guid.Empty
            ? "ExistingUser"
            : "VisitorLead";
        return await MapContactAsync(contact, category: category, includeInvitationToken: false);
    }

    [AllowAnonymous]
    public virtual async Task<LiveChatCrmInvitationContextDto> GetContactAsync(Guid contactId)
    {
        var contact = await ContactRepository.GetAsync(contactId);
        return await MapContactAsync(
            contact,
            category: contact.InvitationToken != null ? "Onboarding" : "VisitorLead",
            includeInvitationToken: false);
    }

    [Authorize]
    public virtual async Task SendInvitationForContactAsync(Guid contactId, string? embedTokenOverride = null)
    {
        var contact = await ContactRepository.GetAsync(contactId);

        if (string.IsNullOrWhiteSpace(contact.Email) && string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            throw new BusinessException(ContactsErrorCodes.PhoneNumberRequired);
        }

        var token = GenerateInvitationToken();
        var expirationDays = await SettingProvider.GetAsync<int>(
            ContactsSettingNames.Invitation.ExpirationDays,
            defaultValue: ContactsConsts.DefaultInvitationExpirationDays);
        var expiresAt = Clock.Now.AddDays(expirationDays);

        var embedToken = string.IsNullOrWhiteSpace(embedTokenOverride)
            ? await ResolveInvitationEmbedTokenAsync()
            : embedTokenOverride.Trim();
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

        await DistributedEventBus.PublishAsync(new ContactInvitationRequestedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = contact.TenantId,
            OccurredAt = Clock.Now,
            ContactId = contact.Id,
            InvitationToken = token,
            InvitationUrl = shortUrl.FullShortUrl,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber,
            FirstName = contact.FirstName,
            Surname = contact.Surname
        });
    }

    [Authorize]
    public virtual async Task<LiveChatCrmCreateUserResultDto> CreateUserAndSendCredentialsAsync(
        CreateLiveChatVisitorUserInput input)
    {
        Check.NotNull(input, nameof(input));
        var contact = await ContactRepository.GetAsync(input.ContactId);

        if (string.IsNullOrWhiteSpace(contact.PhoneNumber))
        {
            throw new BusinessException(ContactsErrorCodes.PhoneNumberRequired);
        }

        if (contact.UserIdentityId.HasValue && contact.UserIdentityId != Guid.Empty)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationAlreadyOnboarded);
        }

        var existingUser = await FindExistingIdentityUserByPhoneAsync(contact.PhoneNumber);
        if (existingUser != null)
        {
            contact.LinkUser(existingUser.Id);
            if (!contact.OnboardedAt.HasValue)
            {
                contact.MarkOnboarded(Clock.Now);
            }

            await ContactRepository.UpdateAsync(contact, autoSave: true);

            return new LiveChatCrmCreateUserResultDto
            {
                UserId = existingUser.Id,
                UserName = existingUser.UserName,
                ContactId = contact.Id
            };
        }

        var userName = string.IsNullOrWhiteSpace(input.UserName)
            ? BuildUserNameFromPhone(contact.PhoneNumber)
            : input.UserName.Trim();

        var domain = await Onboarding.GetDefaultEmailDomainAsync();
        var email = string.IsNullOrWhiteSpace(contact.Email)
            ? $"{userName}@{domain}"
            : contact.Email;

        var password = await CredentialGenerator.GeneratePasswordAsync();
        var user = await IdentityUserAppService.CreateAsync(new IdentityUserCreateDto
        {
            UserName = userName,
            Email = email,
            Name = contact.FirstName,
            Surname = contact.Surname,
            PhoneNumber = TruncatePhone(contact.PhoneNumber),
            Password = password,
            IsActive = true
        });

        var userManager = LazyServiceProvider.LazyGetRequiredService<IdentityUserManager>();
        var identityUser = await userManager.GetByIdAsync(user.Id);
        PortalUserClaims.Tag(identityUser, GuidGenerator);
        (await userManager.UpdateAsync(identityUser)).CheckErrors();

        contact.LinkUser(user.Id);
        contact.MarkOnboarded(Clock.Now);
        await ContactRepository.UpdateAsync(contact, autoSave: true);

        await Onboarding.SendCredentialsAsync(contact.PhoneNumber!, userName, password);

        return new LiveChatCrmCreateUserResultDto
        {
            UserId = user.Id,
            UserName = userName,
            ContactId = contact.Id
        };
    }

    protected virtual async Task<LiveChatCrmInvitationContextDto> ResolveInvitationContextAsync(string invitationToken)
    {
        var contact = await Onboarding.ResolveContactAsync(invitationToken);

        return new LiveChatCrmInvitationContextDto
        {
            ContactId = contact.Id,
            TenantId = contact.TenantId,
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            Surname = contact.Surname,
            Category = "Onboarding",
            PhoneNumber = contact.PhoneNumber,
            TenantName = await ResolveTenantNameAsync(contact.TenantId),
            InvitationToken = invitationToken,
            UserIdentityId = contact.UserIdentityId,
            IsOnboarded = contact.OnboardedAt.HasValue
        };
    }

    protected virtual async Task<LiveChatCrmInvitationContextDto> MapContactAsync(
        Contact contact,
        string category,
        bool includeInvitationToken)
    {
        return new LiveChatCrmInvitationContextDto
        {
            ContactId = contact.Id,
            TenantId = contact.TenantId,
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            Surname = contact.Surname,
            Category = category,
            PhoneNumber = contact.PhoneNumber,
            TenantName = await ResolveTenantNameAsync(contact.TenantId),
            InvitationToken = includeInvitationToken ? contact.InvitationToken ?? string.Empty : string.Empty,
            UserIdentityId = contact.UserIdentityId,
            IsOnboarded = contact.OnboardedAt.HasValue
        };
    }

    protected virtual async Task<string?> ResolveTenantNameAsync(Guid? tenantId)
    {
        if (!tenantId.HasValue || tenantId.Value == Guid.Empty)
        {
            return null;
        }

        var tenantStore = LazyServiceProvider.LazyGetService<ITenantStore>();
        if (tenantStore == null)
        {
            return null;
        }

        var tenant = await tenantStore.FindAsync(tenantId.Value);
        return string.IsNullOrWhiteSpace(tenant?.Name) ? null : tenant.Name;
    }

    protected virtual string NormalizePhone(string phone)
        => Regex.Replace(phone.Trim(), @"\s+", string.Empty);

    protected virtual string DigitsOnly(string? phone)
        => string.IsNullOrWhiteSpace(phone) ? string.Empty : Regex.Replace(phone, @"\D", string.Empty);

    protected virtual bool PhonesMatch(string? left, string? right)
    {
        var leftDigits = DigitsOnly(left);
        var rightDigits = DigitsOnly(right);
        if (leftDigits.Length == 0 || rightDigits.Length == 0)
        {
            return false;
        }

        if (leftDigits == rightDigits)
        {
            return true;
        }

        const int significantDigits = 10;
        if (leftDigits.Length >= significantDigits && rightDigits.Length >= significantDigits)
        {
            return leftDigits[^significantDigits..] == rightDigits[^significantDigits..];
        }

        return false;
    }

    protected virtual async Task<Contact?> FindExistingContactByPhoneAsync(string phone)
    {
        var variants = BuildPhoneLookupVariants(phone);
        var query = await ContactRepository.GetQueryableAsync();

        var exact = await AsyncExecuter.FirstOrDefaultAsync(
            query.Where(c => c.PhoneNumber != null && variants.Contains(c.PhoneNumber)));
        if (exact != null)
        {
            return exact;
        }

        var digits = DigitsOnly(phone);
        if (digits.Length < 7)
        {
            return null;
        }

        var suffix = digits.Length >= 10 ? digits[^10..] : digits;
        var candidates = await AsyncExecuter.ToListAsync(
            query.Where(c => c.PhoneNumber != null && c.PhoneNumber.Contains(suffix)).Take(25));

        return candidates.FirstOrDefault(c => PhonesMatch(c.PhoneNumber, phone));
    }

    protected virtual async Task<IdentityUserData?> FindExistingIdentityUserByPhoneAsync(string phone)
    {
        foreach (var filter in BuildPhoneLookupVariants(phone))
        {
            var page = await IdentityUserIntegrationService.SearchAsync(new UserLookupSearchInputDto
            {
                Filter = filter,
                MaxResultCount = 25,
                SkipCount = 0
            });

            var match = page.Items.FirstOrDefault(u => PhonesMatch(u.PhoneNumber, phone));
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    protected virtual List<string> BuildPhoneLookupVariants(string phone)
    {
        var normalized = NormalizePhone(phone);
        var digits = DigitsOnly(normalized);
        var truncated = TruncatePhone(normalized);
        var variants = new List<string>();

        void Add(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (!variants.Contains(value, StringComparer.Ordinal))
            {
                variants.Add(value);
            }
        }

        Add(normalized);
        Add(truncated);
        Add(digits);
        if (digits.Length > 0)
        {
            Add("+" + digits);
        }

        if (digits.Length > 10)
        {
            Add(digits[^10..]);
            Add("+" + digits[^10..]);
        }

        return variants;
    }

    protected virtual string? TruncatePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return phone;
        }

        return phone.Length <= 16 ? phone : phone[^16..];
    }

    protected virtual string BuildUserNameFromPhone(string phone)
    {
        var digits = Regex.Replace(phone, @"\D", string.Empty);
        if (digits.Length < 4)
        {
            digits = GuidGenerator.Create().ToString("N")[..8];
        }

        return $"u{digits[^Math.Min(12, digits.Length)..]}";
    }

    protected static string GenerateInvitationToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    protected virtual async Task<string> ResolveInvitationEmbedTokenAsync()
    {
        var inboxIdValue = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.LiveChatInboxId);
        if (!Guid.TryParse(inboxIdValue, out var inboxId) || inboxId == Guid.Empty)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }

        try
        {
            var inbox = await LiveChatInboxes.GetAsync(inboxId);
            if (string.IsNullOrWhiteSpace(inbox.EmbedToken))
            {
                throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
            }

            return inbox.EmbedToken;
        }
        catch (EntityNotFoundException)
        {
            throw new BusinessException(ContactsErrorCodes.InvitationInboxNotConfigured);
        }
    }

    protected virtual async Task<string> ResolveInvitationAcceptUrlTemplateAsync()
    {
        var configuredTemplate = await SettingProvider.GetOrNullAsync(ContactsSettingNames.Invitation.AcceptUrlTemplate);
        if (!string.IsNullOrWhiteSpace(configuredTemplate) &&
            configuredTemplate.Contains("/onboarding/c", StringComparison.OrdinalIgnoreCase))
        {
            return "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}";
        }

        return string.IsNullOrWhiteSpace(configuredTemplate)
            ? "/support/chat?embedToken={EmbedToken}&invitation={InvitationToken}"
            : configuredTemplate.Trim();
    }

    protected virtual string BuildInvitationDestinationUrl(string acceptTemplate, string embedToken, string invitationToken)
    {
        return acceptTemplate
            .Replace("{EmbedToken}", Uri.EscapeDataString(embedToken), StringComparison.OrdinalIgnoreCase)
            .Replace("{InvitationToken}", Uri.EscapeDataString(invitationToken), StringComparison.OrdinalIgnoreCase);
    }

    private static ContactOnboardingBridgeContextDto MapToContactDto(LiveChatCrmInvitationContextDto context)
    {
        return new ContactOnboardingBridgeContextDto
        {
            ContactId = context.ContactId,
            TenantId = context.TenantId,
            DisplayName = context.DisplayName,
            FirstName = context.FirstName,
            Surname = context.Surname,
            Category = context.Category,
            PhoneNumber = context.PhoneNumber,
            TenantName = context.TenantName,
            InvitationToken = context.InvitationToken
        };
    }
}
