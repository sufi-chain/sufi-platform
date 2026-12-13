using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

[Authorize]
public class ContactOnboardingMcpAppService : SufiApplicationService
{
    protected IContactOnboardingService Onboarding { get; }
    protected IContactRepository ContactRepository { get; }
    protected IAccountOtpAppService AccountOtp { get; }
    protected OnboardingOtpCaptchaGate CaptchaGate { get; }
    protected IOnboardingCredentialGenerator CredentialGenerator { get; }
    protected IDistributedEventBus DistributedEventBus { get; }
    protected OnboardingToolRateLimiter RateLimiter { get; }
    protected OnboardingSessionProofStore SessionProofs { get; }
    new ICurrentTenant CurrentTenant { get; }

    public ContactOnboardingMcpAppService(
        IContactOnboardingService onboarding,
        IContactRepository contactRepository,
        IAccountOtpAppService accountOtp,
        OnboardingOtpCaptchaGate captchaGate,
        IOnboardingCredentialGenerator credentialGenerator,
        IDistributedEventBus distributedEventBus,
        ICurrentTenant currentTenant,
        OnboardingToolRateLimiter rateLimiter,
        OnboardingSessionProofStore sessionProofs)
    {
        Onboarding = onboarding;
        ContactRepository = contactRepository;
        AccountOtp = accountOtp;
        CaptchaGate = captchaGate;
        CredentialGenerator = credentialGenerator;
        DistributedEventBus = distributedEventBus;
        RateLimiter = rateLimiter;
        SessionProofs = sessionProofs;
        CurrentTenant = currentTenant;
        LocalizationResource = typeof(Localization.ContactsResource);
    }

    [AllowAnonymous]
    [SufiAiMcpPublicWrite]
    [SufiAiMcpTool(ContactOnboardingMcpToolNames.SendOtp,
        "Sends a registration verification code to the onboarding contact's verified mobile phone. "
        + "Do not ask the user for a phone number. Do not pass captcha fields. "
        + "The contact must complete the security check shown in the chat before this tool can send.", Effect = AgentActionEffect.Write)]
    public virtual async Task<SendOnboardingOtpResultDto> SendOnboardingOtpAsync(SendOnboardingOtpInput input)
    {
        await RateLimiter.HitAsync(ContactOnboardingMcpToolNames.SendOtp, input.InvitationToken, OnboardingToolRateLimiter.SendOtpPerSession);
        var contact = await Onboarding.ResolveContactAsync(input.InvitationToken);
        await RateLimiter.HitAsync(ContactOnboardingMcpToolNames.SendOtp + ":phone", contact.PhoneNumber!, OnboardingToolRateLimiter.SendOtpPerPhone);
        using var _ = CurrentTenant.Change(contact.TenantId);

        var useVerifiedSend = await CaptchaGate.UseVerifiedSendAsync(input);
        var sendInput = new SendOtpInput
        {
            Channel = VerificationDeliveryChannel.Sms,
            Identifier = contact.PhoneNumber!,
            CaptchaChallengeId = input.CaptchaChallengeId,
            CaptchaAnswer = input.CaptchaAnswer,
            CaptchaToken = input.CaptchaToken
        };
        var result = useVerifiedSend
            ? await AccountOtp.SendVerifiedRegistrationOtpAsync(sendInput)
            : await AccountOtp.SendRegistrationOtpAsync(sendInput);

        return new SendOnboardingOtpResultDto { Sent = true, ResendAfterSeconds = result.ResendAfterSeconds };
    }

    [AllowAnonymous]
    [SufiAiMcpPublicWrite]
    [SufiAiMcpTool(ContactOnboardingMcpToolNames.VerifyOtp,
        "Verifies the OTP code the contact typed in the chat and returns a registration token.", Effect = AgentActionEffect.Write)]
    public virtual async Task<VerifyOnboardingOtpResultDto> VerifyOnboardingOtpAsync(VerifyOnboardingOtpInput input)
    {
        await RateLimiter.HitAsync(ContactOnboardingMcpToolNames.VerifyOtp, input.InvitationToken, OnboardingToolRateLimiter.VerifyOtpPerSession);
        var contact = await Onboarding.ResolveContactAsync(input.InvitationToken);
        using var _ = CurrentTenant.Change(contact.TenantId);

        var result = await AccountOtp.VerifyRegistrationOtpAsync(new VerifyOtpInput
        {
            Channel = VerificationDeliveryChannel.Sms,
            Identifier = contact.PhoneNumber!,
            Code = input.Code
        });

        await SessionProofs.MarkOtpVerifiedAsync(input.InvitationToken, result.RegistrationToken);
        return new VerifyOnboardingOtpResultDto { RegistrationToken = result.RegistrationToken };
    }

    [AllowAnonymous]
    [SufiAiMcpPublicWrite]
    [SufiAiMcpTool(ContactOnboardingMcpToolNames.RegisterUser,
        "Registers the onboarding contact as a user. Ask the contact for a username (and an email "
        + "if they have one); if they have no email, omit it and one is generated. Generates a strong "
        + "random password internally, creates the account, and SMSes the username + password to the "
        + "contact's verified phone. Returns the new user id; does not ask the contact to choose a password.", Effect = AgentActionEffect.Write)]
    public virtual async Task<RegisterOnboardedUserResultDto> RegisterOnboardedUserAsync(RegisterOnboardedUserInput input)
    {
        await RateLimiter.HitAsync(ContactOnboardingMcpToolNames.RegisterUser, input.InvitationToken, OnboardingToolRateLimiter.RegisterPerSession);
        // sufi-chain#384: the registration token must come from VerifyOtp in this onboarding session.
        await SessionProofs.EnsureOtpVerifiedAsync(input.InvitationToken, input.RegistrationToken);
        var contact = await Onboarding.ResolveContactAsync(input.InvitationToken);
        using var tenantScope = CurrentTenant.Change(contact.TenantId);

        var email = await Onboarding.ResolveEmailAsync(input.InvitationToken, input.UserName, input.Email);
        var password = await CredentialGenerator.GeneratePasswordAsync();

        var user = await AccountOtp.RegisterWithOtpAsync(new RegisterWithOtpDto
        {
            RegistrationToken = input.RegistrationToken,
            UserName = input.UserName,
            Password = password,
            EmailAddress = email,
            AppName = await Onboarding.GetAppNameAsync()
        });

        await Onboarding.SendCredentialsAsync(contact.PhoneNumber!, input.UserName, password);

        await SessionProofs.MarkRegisteredAsync(input.InvitationToken, user.Id);
        return new RegisterOnboardedUserResultDto { UserId = user.Id };
    }

    [AllowAnonymous]
    [SufiAiMcpPublicWrite]
    [SufiAiMcpTool(ContactOnboardingMcpToolNames.Complete,
        "Finalizes onboarding: links the anonymous chat session to the new user, "
        + "revokes the invitation token, and emits ContactOnboardingCompletedEto. "
        + "Call this exactly once after the user is registered.", Effect = AgentActionEffect.Write)]
    public virtual async Task CompleteOnboardingAsync(CompleteOnboardingInput input)
    {
        await RateLimiter.HitAsync(ContactOnboardingMcpToolNames.Complete, input.InvitationToken, OnboardingToolRateLimiter.CompletePerSession);
        Guid? contactId = null;
        Guid? tenantId = null;
        try
        {
            var contact = await ContactRepository.FindByInvitationTokenAsync(input.InvitationToken)
                ?? throw new Volo.Abp.BusinessException(ContactsErrorCodes.InvitationNotFound);
            contactId = contact.Id;
            tenantId = contact.TenantId;

            using (CurrentTenant.Change(contact.TenantId))
            {
                if (contact.OnboardedAt.HasValue)
                {
                    if (contact.UserIdentityId == input.UserId)
                    {
                        return;
                    }

                    throw new Volo.Abp.BusinessException(ContactsErrorCodes.InvitationAlreadyOnboarded);
                }

                if (contact.InvitationRevokedAt.HasValue)
                {
                    throw new Volo.Abp.BusinessException(ContactsErrorCodes.InvitationRevoked);
                }

                if (contact.InvitationExpiresAt.HasValue && contact.InvitationExpiresAt <= Clock.Now)
                {
                    throw new Volo.Abp.BusinessException(ContactsErrorCodes.InvitationExpired);
                }

                // sufi-chain#384: only the user registered (after a verified OTP) in this session can be linked.
                await SessionProofs.EnsureRegisteredAsync(input.InvitationToken, input.UserId);
                contact.MarkOnboarded(Clock.Now);
                contact.LinkUser(input.UserId);
                await ContactRepository.UpdateAsync(contact);

                if (await SettingProvider.IsTrueAsync(ContactsSettingNames.Onboarding.TransferSessionToUser))
                {
                    await Onboarding.TransferSessionToUserAsync(input.InvitationToken, input.SessionId, input.UserId);
                }

                await Onboarding.RevokeInvitationTokenAsync(input.InvitationToken);

                await DistributedEventBus.PublishAsync(new ContactOnboardingCompletedEto
                {
                    Id = GuidGenerator.Create(),
                    TenantId = contact.TenantId,
                    OccurredAt = Clock.Now,
                    ContactId = contact.Id,
                    UserId = input.UserId,
                    SessionId = input.SessionId
                });
            }
        }
        catch (Exception ex)
        {
            if (contactId.HasValue)
            {
                Logger.LogWarning(ex, "Contact onboarding failed for {ContactId}.", contactId);
                await PublishOnboardingFailedAsync(contactId.Value, tenantId, L["ContactOnboardingFailed"]);
            }

            throw;
        }
    }

    /// <summary>
    /// Publishes <see cref="ContactOnboardingFailedEto"/> for retry / dead-letter consumers.
    /// </summary>
    protected virtual async Task PublishOnboardingFailedAsync(Guid contactId, Guid? tenantId, string reason)
    {
        await DistributedEventBus.PublishAsync(new ContactOnboardingFailedEto
        {
            Id = GuidGenerator.Create(),
            TenantId = tenantId,
            OccurredAt = Clock.Now,
            ContactId = contactId,
            Reason = reason
        });
    }
}
