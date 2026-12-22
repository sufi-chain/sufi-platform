using System.Reflection;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.Authentication;
using SufiChain.SufiPlatform.AspNetCore.Authentication.OpenIdConnect;
using SufiChain.SufiPlatform.AspNetCore.Authentication.OpenIdConnect.Controllers;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server.Controllers;
using SufiChain.SufiPlatform.AspNetCore.Authentication.WebAssembly;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.AspNetCore.Authentication.Tests;

public class AuthenticationReviewTests
{
    [Fact]
    public async Task Login_completion_token_is_single_use()
    {
        var store = CreateLoginStore();
        var token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard", rememberMe: true);

        var first = await store.ConsumeAsync(token);
        first.ShouldNotBeNull();
        first.Value.RememberMe.ShouldBeTrue();
        (await store.ConsumeAsync(token)).ShouldBeNull();
    }

    [Fact]
    public async Task Concurrent_login_completion_consume_succeeds_once()
    {
        var store = CreateLoginStore();
        var token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard");

        var results = await Task.WhenAll(
            store.ConsumeAsync(token),
            store.ConsumeAsync(token),
            store.ConsumeAsync(token));

        results.Count(result => result != null).ShouldBe(1);
    }

    [Fact]
    public async Task Two_factor_pending_token_is_single_use()
    {
        var store = new TwoFactorPendingLoginStore(new MemoryCache(new MemoryCacheOptions()));
        var userId = Guid.NewGuid();
        var token = await store.CreateAsync(userId, "/panel/dashboard", rememberMe: true);

        (await store.GetAsync(token)).ShouldNotBeNull();
        var consumed = await store.ConsumeAsync(token);
        consumed.ShouldNotBeNull();
        consumed.Value.userId.ShouldBe(userId);
        (await store.ConsumeAsync(token)).ShouldBeNull();
    }

    [Fact]
    public void Tenant_host_redirect_stays_local_for_unsafe_paths()
    {
        LoginTenantHostRedirect.Build("tenant.example", "app.example", "https", "/panel/dashboard")
            .ShouldBe("https://tenant.example/panel/dashboard");
        LoginTenantHostRedirect.Build("tenant.example", "tenant.example", "https", "/panel/dashboard")
            .ShouldBeNull();
        LoginTenantHostRedirect.Build("tenant.example", "app.example", "https", "//evil.example")
            .ShouldBeNull();
    }

    [Theory]
    [InlineData("/connect/authorize?client_id=app")]
    [InlineData("/connect/authorize")]
    public void Authorize_return_accepts_the_connect_authorize_path(string url)
    {
        OidcAuthorizeReturn.TryRead(url, out var path).ShouldBeTrue();
        path.ShouldBe(url);
    }

    [Theory]
    [InlineData("/connect/authorize.evil")]
    [InlineData("/connect/authorize/../panel/dashboard")]
    [InlineData("/connect/authorizex")]
    [InlineData("https://evil.example/connect/authorize")]
    public void Authorize_return_rejects_lookalike_and_escaping_paths(string url)
    {
        OidcAuthorizeReturn.TryRead(url, out _).ShouldBeFalse();
    }

    [Fact]
    public void Remember_me_issues_a_persistent_cookie()
    {
        LoginCookiePersistence.Create(true).IsPersistent.ShouldBeTrue();
        LoginCookiePersistence.Create(false).IsPersistent.ShouldBeFalse();
    }

    [Fact]
    public async Task Wasm_token_redirect_keeps_the_return_url()
    {
        var inner = Substitute.For<IAccessTokenProvider>();
        inner.RequestAccessToken(Arg.Any<AccessTokenRequestOptions>())
            .Returns(new AccessTokenResult(AccessTokenResultStatus.RequiresRedirect, null!, "/login", null));

        var provider = new SufiAccessTokenProvider(
            inner,
            Options.Create(new SufiAuthenticationOptions()));

        var result = await provider.RequestAccessTokenAsync(new SufiAccessTokenRequestOptions
        {
            ReturnUrl = "/orders"
        });

        result.Status.ShouldBe(SufiAccessTokenResultStatus.RequiresRedirect);
        result.RedirectUrl.ShouldNotBeNull();
        result.RedirectUrl.ShouldContain("returnUrl=");
        result.RedirectUrl.ShouldContain(Uri.EscapeDataString("/orders"));
    }

    [Fact]
    public void OpenIddict_feature_provider_removes_the_abp_authorize_controller()
    {
        var feature = new ControllerFeature();
        feature.Controllers.Add(typeof(Volo.Abp.OpenIddict.Controllers.AuthorizeController).GetTypeInfo());
        feature.Controllers.Add(typeof(AuthorizeController).GetTypeInfo());

        new ExcludeAbpOpenIddictControllerFeatureProvider().PopulateFeature([], feature);

        feature.Controllers.Select(controller => controller.FullName)
            .ShouldBe([typeof(AuthorizeController).FullName]);
    }

    [Fact]
    public async Task Logout_session_continues_after_a_failed_step()
    {
        var signedOut = false;
        await LogoutSession.RunAsync(
            () => throw new InvalidOperationException("log failed"),
            () =>
            {
                signedOut = true;
                return Task.CompletedTask;
            },
            [],
            _ => { });

        signedOut.ShouldBeTrue();
    }

    private static LoginCompletionTokenStore CreateLoginStore()
    {
        return new LoginCompletionTokenStore(
            new MemoryCache(new MemoryCacheOptions()),
            new StubTenantAccessor());
    }

    private sealed class StubTenantAccessor : ICurrentTenantAccessor
    {
        public BasicTenantInfo? Current { get; set; }
    }
}
