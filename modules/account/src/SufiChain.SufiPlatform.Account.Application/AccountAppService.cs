using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Account.Otp;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Identity.Settings;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using Volo.Abp;
using Volo.Abp.Options;
using SufiChain.SufiPlatform.Application.Services;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.Account;

public class AccountAppService : SufiApplicationService, IAccountAppService
{
    protected IdentityUserManager UserManager { get; }
    protected IIdentityUserRepository UserRepository { get; }
    protected IOptions<IdentityOptions> IdentityOptions { get; }
    protected IdentityUserToIdentityUserDtoMapper UserMapper { get; }
    protected ILocalEventBus LocalEventBus { get; }
    protected ICaptchaValidator CaptchaValidator { get; }
    protected IOtpCodeStore OtpCodeStore { get; }
    protected OtpResendCooldownGuard ResendCooldownGuard { get; }
    protected IPhoneConfirmationSessionStore PhoneConfirmationSessions { get; }
    protected IVerificationChannelAvailabilityChecker ChannelAvailabilityChecker { get; }
    new ISettingProvider SettingProvider { get; }

    public AccountAppService(
        IdentityUserManager userManager,
        IIdentityUserRepository userRepository,
        IOptions<IdentityOptions> identityOptions,
        IdentityUserToIdentityUserDtoMapper userMapper,
        ILocalEventBus localEventBus,
        ICaptchaValidator captchaValidator,
        IOtpCodeStore otpCodeStore,
        ISettingProvider settingProvider,
        OtpResendCooldownGuard resendCooldownGuard,
        IPhoneConfirmationSessionStore phoneConfirmationSessions,
        IVerificationChannelAvailabilityChecker channelAvailabilityChecker)
    {
        UserManager = userManager;
        UserRepository = userRepository;
        IdentityOptions = identityOptions;
        UserMapper = userMapper;
        LocalEventBus = localEventBus;
        CaptchaValidator = captchaValidator;
        OtpCodeStore = otpCodeStore;
        SettingProvider = settingProvider;
        ResendCooldownGuard = resendCooldownGuard;
        PhoneConfirmationSessions = phoneConfirmationSessions;
        ChannelAvailabilityChecker = channelAvailabilityChecker;
    }

    [AllowAnonymous]
    public virtual async Task<AccountRegistrationResultDto> RegisterAsync(RegisterDto input)
    {
        await IdentitySelfRegistrationRules.EnsureEnabledAsync(SettingProvider);
        if (!await SelfRegistrationPolicy.IsEnabledAsync(SettingProvider))
        {
            throw new BusinessException(IdentitySecurityErrorCodes.SelfRegistrationDisabled);
        }

        if (await OtpPhoneFirstRegistrationRules.IsEnabledAsync(SettingProvider, ChannelAvailabilityChecker))
        {
            throw new BusinessException(AccountErrorCodes.PhoneFirstRegistrationRequired);
        }

        await ValidateCaptchaAsync(input, CaptchaPurpose.Register);

        var requirePhoneConfirmation = await IdentityPhoneConfirmationRules.IsRequiredForRegistrationAsync(SettingProvider);
        if (string.IsNullOrWhiteSpace(input.PhoneNumber))
        {
            throw new BusinessException(IdentitySecurityErrorCodes.PhoneNumberRequired);
        }

        var phone = VerificationIdentifierHelper.NormalizePhone(input.PhoneNumber);
        if (await VerificationIdentifierHelper.FindByPhoneNumberAsync(UserRepository, phone) != null)
        {
            throw new BusinessException(IdentitySecurityErrorCodes.PhoneNumberAlreadyInUse);
        }

        if (!RegistrationEmailResolver.TryResolve(input.UserName, input.EmailAddress, out var email, out var emailError))
        {
            throw new BusinessException(
                emailError == "InvalidMailboxUserName"
                    ? AccountErrorCodes.InvalidMailboxUserName
                    : AccountErrorCodes.InvalidEmail);
        }

        var assignedMailbox = string.IsNullOrWhiteSpace(input.EmailAddress);

        var user = new IdentityUser(
            GuidGenerator.Create(),
            input.UserName,
            email,
            CurrentTenant.Id
        );
        PortalUserClaims.Tag(user, GuidGenerator);

        await IdentityOptions.SetAsync();
        (await UserManager.CreateAsync(user, input.Password)).CheckErrors();

        await UserManager.SetEmailAsync(user, email);
        await UserManager.AddDefaultRolesAsync(user);

        user.SetPhoneNumber(phone, confirmed: false);
        (await UserManager.UpdateAsync(user)).CheckErrors();
        if (requirePhoneConfirmation)
        {
            await SendRegistrationPhoneConfirmationCodeAsync(user, phone);
        }

        string? confirmationToken = null;
        if (assignedMailbox)
        {
            var mailboxToken = await UserManager.GenerateEmailConfirmationTokenAsync(user);
            (await UserManager.ConfirmEmailAsync(user, mailboxToken)).CheckErrors();
        }
        else if (await IdentityEmailConfirmationRules.ShouldSendRegistrationConfirmationEmailAsync(SettingProvider))
        {
            confirmationToken = await UserManager.GenerateEmailConfirmationTokenAsync(user);
        }

        await LocalEventBus.PublishAsync(new UserRegisteredEvent
        {
            UserId = user.Id,
            Email = email,
            AppName = input.AppName,
            EmailConfirmationToken = confirmationToken,
            ReturnUrl = input.ReturnUrl,
            ReturnUrlHash = input.ReturnUrlHash
        });

        return await ToRegistrationResultAsync(user);
    }

    [AllowAnonymous]
    public virtual async Task SendPasswordResetCodeAsync(SendPasswordResetCodeDto input)
    {
        await ValidateCaptchaAsync(input, CaptchaPurpose.ForgotPassword);

        // Token generation and the reset email run after this method returns. A known address
        // must not take longer than an unknown one, or the response time reveals which emails exist.
        var started = Stopwatch.GetTimestamp();
        var user = await FindPasswordResetRecipientAsync(input.Email);
        if (user != null)
        {
            try
            {
                await QueuePasswordResetDeliveryAsync(user, input);
            }
            catch (Exception exception)
            {
                // A queue failure must not become a 500 for a known address. The response stays
                // the same success the unknown address returns, after the same floor.
                LogPasswordResetQueueFailure(exception, user);
            }
        }

        await HoldPasswordResetResponseAsync(started);
    }

    /// <summary>
    /// Floor for a completed reset request. Both a known and an unknown address wait out whatever
    /// part of this remains after the lookup, so the response time is not a side channel.
    /// </summary>
    protected virtual TimeSpan PasswordResetResponseFloor => TimeSpan.FromMilliseconds(300);

    protected virtual void LogPasswordResetQueueFailure(Exception exception, IdentityUser user)
    {
        Logger.LogWarning(
            exception,
            "Password reset delivery could not be queued for user {UserId}.",
            user.Id);
    }

    protected virtual Task QueuePasswordResetDeliveryAsync(IdentityUser user, SendPasswordResetCodeDto input)
    {
        return BackgroundJobManager.EnqueueAsync(new PasswordResetDeliveryArgs
        {
            TenantId = CurrentTenant.Id,
            UserId = user.Id,
            Email = input.Email,
            AppName = input.AppName,
            ReturnUrl = input.ReturnUrl,
            ReturnUrlHash = input.ReturnUrlHash
        });
    }

    protected virtual async Task HoldPasswordResetResponseAsync(long startedTimestamp)
    {
        while (Stopwatch.GetElapsedTime(startedTimestamp) < PasswordResetResponseFloor)
        {
            var remaining = PasswordResetResponseFloor - Stopwatch.GetElapsedTime(startedTimestamp);
            await Task.Delay(remaining);
        }
    }

    protected IBackgroundJobManager BackgroundJobManager =>
        LazyServiceProvider.LazyGetRequiredService<IBackgroundJobManager>();

    [AllowAnonymous]
    public virtual async Task<bool> VerifyPasswordResetTokenAsync(VerifyPasswordResetTokenInput input)
    {
        var user = await UserRepository.FindAsync(input.UserId);
        if (user == null)
        {
            return false;
        }

        return await UserManager.VerifyUserTokenAsync(
            user,
            UserManager.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            input.ResetToken
        );
    }

    [AllowAnonymous]
    public virtual async Task ResetPasswordAsync(ResetPasswordDto input)
    {
        await IdentityOptions.SetAsync();
        var user = await UserRepository.GetAsync(input.UserId);

        (await UserManager.ResetPasswordAsync(user, input.ResetToken, input.Password))
            .CheckErrors();
    }

    [AllowAnonymous]
    public virtual async Task SendEmailConfirmationTokenAsync(SendEmailConfirmationTokenDto input)
    {
        await ValidateCaptchaAsync(input, CaptchaPurpose.EmailConfirmationResend);

        var user = await UserManager.FindByEmailAsync(input.Email);
        if (user == null || user.EmailConfirmed)
        {
            return;
        }

        var confirmationToken = await UserManager.GenerateEmailConfirmationTokenAsync(user);

        await LocalEventBus.PublishAsync(new UserRegisteredEvent
        {
            UserId = user.Id,
            Email = input.Email,
            AppName = input.AppName ?? string.Empty,
            EmailConfirmationToken = confirmationToken,
            ReturnUrl = input.ReturnUrl,
            ReturnUrlHash = input.ReturnUrlHash
        });
    }

    [AllowAnonymous]
    public virtual async Task ConfirmEmailAsync(ConfirmEmailDto input)
    {
        var user = await UserRepository.GetAsync(input.UserId);

        (await UserManager.ConfirmEmailAsync(user, input.ConfirmationToken)).CheckErrors();
    }

    [AllowAnonymous]
    public virtual async Task<PhoneConfirmationStateDto> GetPhoneConfirmationStateAsync(string? sessionToken)
    {
        var userId = await PhoneConfirmationAccess.ResolveUserIdAsync(CurrentUser, PhoneConfirmationSessions, sessionToken);
        var user = await UserRepository.GetAsync(userId);
        return new PhoneConfirmationStateDto
        {
            UserId = user.Id,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            EmailConfirmed = user.EmailConfirmed,
            EmailConfirmationRequired = await IdentityEmailConfirmationRules.IsSignInBlockedUntilEmailConfirmedAsync(SettingProvider)
                && !user.EmailConfirmed,
            Email = user.Email
        };
    }

    [AllowAnonymous]
    public virtual async Task<OtpSendResultDto> SendPhoneConfirmationCodeAsync(SendPhoneConfirmationCodeDto input)
    {
        var userId = await PhoneConfirmationAccess.ResolveUserIdAsync(
            CurrentUser,
            PhoneConfirmationSessions,
            input.SessionToken);
        var user = await UserRepository.GetAsync(userId);
        if (!await IdentityPhoneConfirmationRules.IsSmsProviderConfiguredAsync(SettingProvider))
        {
            throw new BusinessException(IdentitySecurityErrorCodes.VerificationChannelUnavailable);
        }

        var phone = string.IsNullOrWhiteSpace(input.PhoneNumber)
            ? user.PhoneNumber
            : VerificationIdentifierHelper.NormalizePhone(input.PhoneNumber);
        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new BusinessException(IdentitySecurityErrorCodes.PhoneNumberRequired);
        }

        PhoneConfirmationPhoneChange.EnsureCanAssign(user, phone);
        if (user.PhoneNumberConfirmed)
        {
            return new OtpSendResultDto();
        }

        var resendAfterSeconds = await ResendCooldownGuard.EnsureAllowedAsync(VerificationDeliveryChannel.Sms, phone);

        if (!string.Equals(user.PhoneNumber, phone, StringComparison.Ordinal))
        {
            user.SetPhoneNumber(phone, confirmed: false);
            (await UserManager.UpdateAsync(user)).CheckErrors();
        }

        await SendPhoneConfirmationCodeAsync(user, phone);

        return new OtpSendResultDto { ResendAfterSeconds = resendAfterSeconds };
    }

    [AllowAnonymous]
    public virtual async Task<ConfirmPhoneNumberResultDto> ConfirmPhoneNumberAsync(ConfirmPhoneNumberDto input)
    {
        var userId = await PhoneConfirmationAccess.ResolveUserIdAsync(
            CurrentUser,
            PhoneConfirmationSessions,
            input.SessionToken);
        var user = await UserRepository.GetAsync(userId);
        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            throw new BusinessException(IdentitySecurityErrorCodes.PhoneNumberRequired);
        }

        if (!user.PhoneNumberConfirmed)
        {
            var phone = VerificationIdentifierHelper.NormalizePhone(user.PhoneNumber);
            if (!await VerifyPhoneConfirmationCodeAsync(phone, input.Code))
            {
                throw new BusinessException(IdentitySecurityErrorCodes.OtpInvalidOrExpired);
            }

            user.SetPhoneNumber(phone, confirmed: true);
            (await UserManager.UpdateAsync(user)).CheckErrors();
            await PhoneConfirmationSessions.RevokeAsync(input.SessionToken);
        }

        var emailConfirmationRequired = await IdentityEmailConfirmationRules.IsSignInBlockedUntilEmailConfirmedAsync(SettingProvider)
            && !user.EmailConfirmed;
        return new ConfirmPhoneNumberResultDto
        {
            EmailConfirmationStillRequired = emailConfirmationRequired,
            Email = user.Email
        };
    }

    [AllowAnonymous]
    public virtual async Task<bool> VerifyEmailConfirmationTokenAsync(VerifyEmailConfirmationTokenInput input)
    {
        var user = await UserRepository.FindAsync(input.UserId);
        if (user == null || user.EmailConfirmed)
        {
            return false;
        }

        return await UserManager.VerifyUserTokenAsync(
            user,
            UserManager.Options.Tokens.EmailConfirmationTokenProvider,
            "EmailConfirmation",
            input.ConfirmationToken
        );
    }

    /// <summary>
    /// A cooldown hit must not fail the registration itself; the user can resend from the phone confirmation page.
    /// </summary>
    protected virtual async Task SendRegistrationPhoneConfirmationCodeAsync(IdentityUser user, string phone)
    {
        try
        {
            await ResendCooldownGuard.EnsureAllowedAsync(VerificationDeliveryChannel.Sms, phone);
        }
        catch (BusinessException ex) when (ex.Code == IdentitySecurityErrorCodes.OtpResendCooldown)
        {
            return;
        }

        await SendPhoneConfirmationCodeAsync(user, phone);
    }

    protected virtual async Task SendPhoneConfirmationCodeAsync(IdentityUser user, string phone)
    {
        var maxPerHour = await SettingProvider.GetAsync<int>(IdentitySettingNames.Otp.RateLimitPerIdentifierPerHour);
        var allowed = await OtpCodeStore.TryIncrementRateLimitAsync(
            VerificationPurpose.PhoneConfirmation,
            VerificationDeliveryChannel.Sms,
            phone,
            maxPerHour);
        if (!allowed)
        {
            throw new BusinessException(IdentitySecurityErrorCodes.OtpRateLimitExceeded);
        }

        var length = await SettingProvider.GetAsync<int>(IdentitySettingNames.Tokens.OtpLength);
        var code = OtpCodeGenerator.Generate(length);
        var expirationMinutes = await SettingProvider.GetAsync<int>(IdentitySettingNames.Tokens.OtpTokenLifespanMinutes);
        await OtpCodeStore.StoreAsync(
            VerificationPurpose.PhoneConfirmation,
            VerificationDeliveryChannel.Sms,
            phone,
            new OtpCacheItem
            {
                CodeHash = OtpCodeHasher.Hash(code),
                Attempts = 0,
                UserId = user.Id
            },
            expirationMinutes);

        await LocalEventBus.PublishAsync(new VerificationCodeRequestedEvent
        {
            UserId = user.Id,
            Identifier = phone,
            Code = code,
            Purpose = VerificationPurpose.PhoneConfirmation,
            PreferredChannel = VerificationDeliveryChannel.Sms,
            AppName = "Account"
        });
    }

    protected virtual async Task<bool> VerifyPhoneConfirmationCodeAsync(string phone, string code)
    {
        var cacheItem = await OtpCodeStore.GetAsync(
            VerificationPurpose.PhoneConfirmation,
            VerificationDeliveryChannel.Sms,
            phone);
        if (cacheItem == null || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var maxAttempts = await SettingProvider.GetAsync<int>(IdentitySettingNames.Otp.MaxAttemptsPerCode);
        if (maxAttempts > 0 && cacheItem.Attempts >= maxAttempts)
        {
            await OtpCodeStore.RemoveAsync(VerificationPurpose.PhoneConfirmation, VerificationDeliveryChannel.Sms, phone);
            return false;
        }

        if (!string.Equals(cacheItem.CodeHash, OtpCodeHasher.Hash(code), StringComparison.OrdinalIgnoreCase))
        {
            cacheItem.Attempts++;
            var expirationMinutes = await SettingProvider.GetAsync<int>(IdentitySettingNames.Tokens.OtpTokenLifespanMinutes);
            await OtpCodeStore.StoreAsync(
                VerificationPurpose.PhoneConfirmation,
                VerificationDeliveryChannel.Sms,
                phone,
                cacheItem,
                expirationMinutes);
            return false;
        }

        await OtpCodeStore.RemoveAsync(VerificationPurpose.PhoneConfirmation, VerificationDeliveryChannel.Sms, phone);
        return true;
    }

    protected virtual async Task<AccountRegistrationResultDto> ToRegistrationResultAsync(IdentityUser user)
    {
        var result = new AccountRegistrationResultDto();
        UserMapper.Map(user, result);
        if (!user.PhoneNumberConfirmed && PhoneConfirmationSessions.IsSupported)
        {
            result.PhoneConfirmationToken = await PhoneConfirmationSessions.CreateAsync(user.Id);
        }

        return result;
    }

    protected virtual Task<IdentityUser?> FindPasswordResetRecipientAsync(string email)
    {
        return UserManager.FindByEmailAsync(email);
    }

    protected virtual async Task ValidateCaptchaAsync(CaptchaInputDto input, CaptchaPurpose purpose)
    {
        var result = await CaptchaValidator.ValidateAsync(new CaptchaValidationContext
        {
            Purpose = purpose,
            ChallengeId = input.CaptchaChallengeId,
            Answer = input.CaptchaAnswer,
            Token = input.CaptchaToken
        });

        if (!result.IsValid)
        {
            throw new BusinessException(IdentitySecurityErrorCodes.CaptchaValidationFailed);
        }
    }
}
