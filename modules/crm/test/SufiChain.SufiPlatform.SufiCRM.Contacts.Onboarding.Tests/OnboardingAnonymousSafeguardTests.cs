using System.Reflection;
using Microsoft.Extensions.Caching.Distributed;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using SufiChain.SufiPlatform.Account;
using SufiChain.SufiPlatform.Captcha;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding.Tests;

/// <summary>
/// sufi-chain#384 slice 4: the four onboarding tools are the only anonymous write allowlist entries,
/// so they carry their own safeguards: per-session/per-phone rate limits and session-bound OTP proof.
/// </summary>
public class OnboardingAnonymousSafeguardTests
{
    [Fact]
    public void Exactly_the_four_onboarding_tools_are_on_the_public_write_allowlist()
    {
        var marked = typeof(ContactOnboardingMcpAppService)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<SufiAiMcpPublicWriteAttribute>() is not null)
            .Select(m => m.GetCustomAttribute<SufiAiMcpToolAttribute>()!.Name)
            .ToList();

        marked.ShouldBe(new[]
        {
            ContactOnboardingMcpToolNames.SendOtp,
            ContactOnboardingMcpToolNames.VerifyOtp,
            ContactOnboardingMcpToolNames.RegisterUser,
            ContactOnboardingMcpToolNames.Complete
        }, ignoreOrder: true);
    }

    [Fact]
    public async Task RegisterUser_without_a_verified_otp_in_this_session_is_refused()
    {
        var f = new Fixture();

        var ex = await Should.ThrowAsync<BusinessException>(() => f.Service.RegisterOnboardedUserAsync(
            new RegisterOnboardedUserInput { InvitationToken = "invite-a", RegistrationToken = "forged", UserName = "eve" }));

        ex.Code.ShouldBe(ContactsErrorCodes.OnboardingOtpNotVerified);
        await f.AccountOtp.DidNotReceiveWithAnyArgs().RegisterWithOtpAsync(default!);
    }

    [Fact]
    public async Task Registration_token_verified_in_another_session_is_refused()
    {
        var f = new Fixture();
        await f.Proofs.MarkOtpVerifiedAsync("invite-a", "token-a");

        await f.Proofs.EnsureOtpVerifiedAsync("invite-a", "token-a");
        (await Should.ThrowAsync<BusinessException>(() => f.Proofs.EnsureOtpVerifiedAsync("invite-b", "token-a")))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingOtpNotVerified);
        (await Should.ThrowAsync<BusinessException>(() => f.Proofs.EnsureOtpVerifiedAsync("invite-a", "token-x")))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingOtpNotVerified);
    }

    [Fact]
    public async Task Complete_only_links_the_user_registered_in_this_session()
    {
        var f = new Fixture();
        var registered = Guid.NewGuid();
        await f.Proofs.MarkRegisteredAsync("invite-a", registered);

        await f.Proofs.EnsureRegisteredAsync("invite-a", registered);
        (await Should.ThrowAsync<BusinessException>(() => f.Proofs.EnsureRegisteredAsync("invite-a", Guid.NewGuid())))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingUserNotRegistered);
        (await Should.ThrowAsync<BusinessException>(() => f.Proofs.EnsureRegisteredAsync("invite-b", registered)))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingUserNotRegistered);
    }

    [Fact]
    public async Task SendOtp_rate_limit_trips_per_session()
    {
        var f = new Fixture();
        f.Onboarding.ResolveContactAsync(Arg.Any<string>())
            .ThrowsAsync(new BusinessException(ContactsErrorCodes.InvitationNotFound));
        var input = new SendOnboardingOtpInput { InvitationToken = "invite-a" };

        for (var i = 0; i < OnboardingToolRateLimiter.SendOtpPerSession; i++)
        {
            (await Should.ThrowAsync<BusinessException>(() => f.Service.SendOnboardingOtpAsync(input)))
                .Code.ShouldBe(ContactsErrorCodes.InvitationNotFound);
        }

        (await Should.ThrowAsync<BusinessException>(() => f.Service.SendOnboardingOtpAsync(input)))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingRateLimited);

        // Another onboarding session is not affected.
        (await Should.ThrowAsync<BusinessException>(() => f.Service.SendOnboardingOtpAsync(
                new SendOnboardingOtpInput { InvitationToken = "invite-b" })))
            .Code.ShouldBe(ContactsErrorCodes.InvitationNotFound);
    }

    [Fact]
    public async Task Per_phone_limit_trips_across_sessions()
    {
        var f = new Fixture();
        for (var i = 0; i < OnboardingToolRateLimiter.SendOtpPerPhone; i++)
        {
            await f.Limiter.HitAsync("crm.onboarding.send_otp:phone", "+989120000000", OnboardingToolRateLimiter.SendOtpPerPhone);
        }

        (await Should.ThrowAsync<BusinessException>(() =>
                f.Limiter.HitAsync("crm.onboarding.send_otp:phone", "+989120000000", OnboardingToolRateLimiter.SendOtpPerPhone)))
            .Code.ShouldBe(ContactsErrorCodes.OnboardingRateLimited);
    }

    private sealed class Fixture
    {
        public Fixture()
        {
            var cache = Substitute.For<IDistributedCache<string>>();
            cache.GetAsync(Arg.Any<string>(), Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Items.GetValueOrDefault(call.ArgAt<string>(0)));
            cache.SetAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DistributedCacheEntryOptions?>(),
                    Arg.Any<bool?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    Items[call.ArgAt<string>(0)] = call.ArgAt<string>(1);
                    return Task.CompletedTask;
                });

            Limiter = new OnboardingToolRateLimiter(cache);
            Proofs = new OnboardingSessionProofStore(cache);
            Onboarding = Substitute.For<IContactOnboardingService>();
            AccountOtp = Substitute.For<IAccountOtpAppService>();
            Service = new ContactOnboardingMcpAppService(
                Onboarding,
                Substitute.For<IContactRepository>(),
                AccountOtp,
                new OnboardingOtpCaptchaGate(Substitute.For<ICaptchaValidator>(), new OnboardingOtpCaptchaProofStore(cache)),
                Substitute.For<IOnboardingCredentialGenerator>(),
                Substitute.For<IDistributedEventBus>(),
                Substitute.For<ICurrentTenant>(),
                Limiter,
                Proofs);
        }

        public Dictionary<string, string> Items { get; } = new();
        public OnboardingToolRateLimiter Limiter { get; }
        public OnboardingSessionProofStore Proofs { get; }
        public IContactOnboardingService Onboarding { get; }
        public IAccountOtpAppService AccountOtp { get; }
        public ContactOnboardingMcpAppService Service { get; }
    }
}
