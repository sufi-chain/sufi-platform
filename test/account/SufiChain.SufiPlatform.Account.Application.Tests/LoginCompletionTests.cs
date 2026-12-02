using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.Authentication;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server;
using SufiChain.SufiPlatform.AspNetCore.Authentication.Server.Controllers;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.UI.Abstractions.Account;
using IdentityUser = SufiChain.SufiPlatform.Identity.IdentityUser;
using ICurrentTenant = Volo.Abp.MultiTenancy.ICurrentTenant;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Uow;
using Xunit;

namespace SufiChain.SufiPlatform.Account;

public class LoginCompletionTests
{
    [Fact]
    public async Task Token_stores_the_tenant_that_was_current_when_it_was_issued()
    {
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var ambient = new AmbientTenant();
        var clock = new ManualTime();
        var store = new LoginCompletionTokenStore(new MemoryCache(new MemoryCacheOptions()), ambient, clock);
        string token;
        using (ambient.Change(tenantId, "Acme"))
        {
            token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard", rememberMe: true);
        }

        using (ambient.Change(Guid.NewGuid(), "Other"))
        {
            var consumed = await store.ConsumeAsync(token);
            consumed.ShouldNotBeNull();
            consumed.Value.TenantId.ShouldBe(tenantId);
            consumed.Value.RememberMe.ShouldBeTrue();
            consumed.Value.ReturnUrl.ShouldBe("/panel/dashboard");
        }

        (await store.ConsumeAsync(token)).ShouldBeNull();
    }

    [Fact]
    public async Task Token_for_the_host_has_no_tenant()
    {
        var ambient = new AmbientTenant();
        var store = new LoginCompletionTokenStore(new MemoryCache(new MemoryCacheOptions()), ambient, new ManualTime());
        var token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard");
        var consumed = await store.ConsumeAsync(token);
        consumed.ShouldNotBeNull();
        consumed.Value.TenantId.ShouldBeNull();
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var ambient = new AmbientTenant();
        var store = new LoginCompletionTokenStore(new MemoryCache(new MemoryCacheOptions()), ambient, new ManualTime());
        var token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard");
        (await store.ConsumeAsync(token + "x")).ShouldBeNull();
        (await store.ConsumeAsync(" ")).ShouldBeNull();
        (await store.ConsumeAsync(token)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        var clock = new ManualTime();
        var store = new LoginCompletionTokenStore(new MemoryCache(new MemoryCacheOptions()), new AmbientTenant(), clock);
        var token = await store.CreateAsync(Guid.NewGuid(), "/panel/dashboard");
        clock.UtcNow = clock.UtcNow.AddMinutes(1).AddSeconds(1);
        (await store.ConsumeAsync(token)).ShouldBeNull();
    }

    [Fact]
    public void Tenant_host_redirect_stays_on_the_primary_host_and_rejects_a_non_local_path()
    {
        LoginTenantHostRedirect.Build("acme.sufichain.com", "acme.sufichain.com", "https", "/panel/dashboard").ShouldBeNull();
        LoginTenantHostRedirect.Build("acme.sufichain.com", "stage.sufichain.com", "https", "/panel/dashboard")
            .ShouldBe("https://acme.sufichain.com/panel/dashboard");
        LoginTenantHostRedirect.Build("acme.sufichain.com", "stage.sufichain.com", "https", "https://evil.example").ShouldBeNull();
        LoginTenantHostRedirect.Build("acme.sufichain.com", "stage.sufichain.com", "https", "//evil.example").ShouldBeNull();
        LoginTenantHostRedirect.Build(null, "stage.sufichain.com", "https", "/panel/dashboard").ShouldBeNull();
    }

    [Fact]
    public async Task CompleteLogin_signs_in_a_tenant_user_when_the_request_has_no_tenant()
    {
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var user = new IdentityUser(Guid.NewGuid(), "ada", "ada@acme.test", tenantId);
        var harness = await Harness.CreateAsync(user);
        string token;
        using (harness.Ambient.Change(tenantId, "Acme"))
        {
            token = await harness.Store.CreateAsync(user.Id, "/panel/admin/chat", rememberMe: true);
        }

        harness.Redirector!.Url = "https://acme.sufichain.com/panel/admin/chat";
        IActionResult result;
        using (harness.Ambient.Change(null))
        {
            result = await harness.Controller.CompleteLogin(token, "/panel/admin/chat");
        }

        var redirect = result.ShouldBeOfType<RedirectResult>();
        redirect.Url.ShouldBe("https://acme.sufichain.com/panel/admin/chat");
        harness.Redirector.Calls.ShouldBe(1);
        harness.Redirector.TenantId.ShouldBe(tenantId);
        harness.Capture.Principal.ShouldNotBeNull();
        harness.Capture.Principal!.FindFirst(AbpClaimTypes.TenantId)!.Value.ShouldBe(tenantId.ToString("D"));
        harness.Capture.Persistent.ShouldBe(true);
        harness.SetCookieHeader().ShouldContain(tenantId.ToString());
    }

    [Fact]
    public async Task CompleteLogin_signs_in_a_host_user_and_clears_a_tenant_cookie()
    {
        var user = new IdentityUser(Guid.NewGuid(), "admin", "admin@host.test");
        var harness = await Harness.CreateAsync(user);
        var token = await harness.Store.CreateAsync(user.Id, "/panel/dashboard", rememberMe: false);
        var other = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        IActionResult result;
        using (harness.Ambient.Change(other, "Wrong"))
        {
            result = await harness.Controller.CompleteLogin(token, "/panel/dashboard");
        }

        result.ShouldBeOfType<RedirectResult>().Url.ShouldBe("/panel/dashboard");
        harness.Capture.Principal.ShouldNotBeNull();
        harness.Capture.Principal!.FindFirst(AbpClaimTypes.TenantId).ShouldBeNull();
        harness.Capture.Persistent.ShouldBe(false);
        harness.SetCookieHeader().ShouldContain("__tenant=");
        harness.SetCookieHeader().ShouldNotContain(other.ToString());
    }

    [Fact]
    public async Task CompleteLogin_rejects_a_tampered_token_and_an_expired_token()
    {
        var user = new IdentityUser(Guid.NewGuid(), "admin", "admin@host.test");
        var harness = await Harness.CreateAsync(user);
        var tampered = await harness.Controller.CompleteLogin("not-a-token", "/panel/dashboard");
        tampered.ShouldBeOfType<RedirectResult>().Url.ShouldContain("error=LoginTokenExpired");
        harness.Capture.Principal.ShouldBeNull();

        var token = await harness.Store.CreateAsync(user.Id, "/panel/dashboard");
        harness.Clock.UtcNow = harness.Clock.UtcNow.AddMinutes(2);
        var expired = await harness.Controller.CompleteLogin(token, "/panel/dashboard");
        expired.ShouldBeOfType<RedirectResult>().Url.ShouldContain("error=LoginTokenExpired");
        harness.Capture.Principal.ShouldBeNull();
    }

    [Fact]
    public async Task CompleteLogin_rejects_a_token_replay()
    {
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var user = new IdentityUser(Guid.NewGuid(), "ada", "ada@acme.test", tenantId);
        var harness = await Harness.CreateAsync(user);
        string token;
        using (harness.Ambient.Change(tenantId, "Acme"))
        {
            token = await harness.Store.CreateAsync(user.Id, "/panel/dashboard", rememberMe: false);
        }

        using (harness.Ambient.Change(tenantId, "Acme"))
        {
            var first = await harness.Controller.CompleteLogin(token, "/panel/dashboard");
            first.ShouldBeOfType<RedirectResult>().Url.ShouldBe("/panel/dashboard");
            var second = await harness.Controller.CompleteLogin(token, "/panel/dashboard");
            second.ShouldBeOfType<RedirectResult>().Url.ShouldContain("error=LoginTokenExpired");
        }
    }

    private sealed class Harness
    {
        public required AmbientTenant Ambient { get; init; }
        public required LoginCompletionTokenStore Store { get; init; }
        public required ManualTime Clock { get; init; }
        public required TestController Controller { get; init; }
        public required AuthCapture Capture { get; init; }
        public required DefaultHttpContext Http { get; init; }
        public RedirectCapture? Redirector { get; set; }

        public string SetCookieHeader() => Http.Response.Headers.SetCookie.ToString();

        public static Task<Harness> CreateAsync(IdentityUser user) => CreateAsync(new[] { user });

        public static Task<Harness> CreateAsync(IReadOnlyList<IdentityUser> users)
        {
            var ambient = new AmbientTenant();
            var clock = new ManualTime();
            var store = new LoginCompletionTokenStore(new MemoryCache(new MemoryCacheOptions()), ambient, clock);
            var capture = new AuthCapture();
            var redirector = new RedirectCapture();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICurrentTenant>(ambient);
            services.AddSingleton<ICurrentTenantAccessor>(ambient);
            services.AddSingleton(store);
            services.AddSingleton(capture);
            services.AddSingleton<ILoginTenantHostRedirect>(redirector);
            services.AddSingleton<ISettingProvider>(new EmptySettings());
            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, RecordingAuthHandler>(
                IdentityConstants.ApplicationScheme,
                _ => { });
            var provider = services.BuildServiceProvider();
            var http = new DefaultHttpContext { RequestServices = provider };
            http.Request.Scheme = "https";
            http.Request.Host = new HostString("stage.sufichain.com");

            var userManager = CreateUserManager(provider, users, ambient);
            var signIn = CreateSignInManager(userManager);
            var security = Substitute.For<IAccountSecurityLogAppService>();
            security.SaveLoginEventAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>())
                .Returns(Task.CompletedTask);
            var controller = new TestController(
                Options.Create(new SufiAuthenticationOptions()),
                store,
                signIn,
                userManager,
                Options.Create(new TenantSwitchOptions()),
                security)
            {
                ControllerContext = new ControllerContext { HttpContext = http },
                LazyServiceProvider = new AbpLazyServiceProvider(provider),
                Url = LocalUrl()
            };

            return Task.FromResult(new Harness
            {
                Ambient = ambient,
                Store = store,
                Clock = clock,
                Controller = controller,
                Capture = capture,
                Http = http,
                Redirector = redirector
            });
        }

        private static IdentityUserManager CreateUserManager(
            IServiceProvider services,
            IReadOnlyList<IdentityUser> users,
            AmbientTenant ambient)
        {
            var cancellation = Substitute.For<ICancellationTokenProvider>();
            var store = Substitute.For<IdentityUserStore>(
                Substitute.For<IIdentityUserRepository>(),
                Substitute.For<IIdentityRoleRepository>(),
                Substitute.For<IGuidGenerator>(),
                cancellation,
                Substitute.For<IUnitOfWorkManager>());
            var options = new IdentityOptions();
            options.Tokens.ProviderMap.Clear();
            var manager = Substitute.For<IdentityUserManager>(
                store,
                Substitute.For<IIdentityRoleRepository>(),
                Substitute.For<IIdentityUserRepository>(),
                Options.Create(options),
                Substitute.For<IPasswordHasher<IdentityUser>>(),
                Array.Empty<IUserValidator<IdentityUser>>(),
                Array.Empty<IPasswordValidator<IdentityUser>>(),
                Substitute.For<ILookupNormalizer>(),
                new IdentityErrorDescriber(),
                services,
                NullLogger<IdentityUserManager>.Instance,
                cancellation,
                Substitute.For<IOrganizationUnitRepository>(),
                Substitute.For<IIdentityLinkUserRepository>());
            manager.FindByIdAsync(Arg.Any<string>()).Returns(call =>
            {
                var id = Guid.Parse(call.Arg<string>());
                return users.FirstOrDefault(user => user.Id == id && user.TenantId == ambient.Id);
            });
            return manager;
        }

        private static SignInManager<IdentityUser> CreateSignInManager(IdentityUserManager users)
        {
            var signIn = Substitute.For<SignInManager<IdentityUser>>(
                users,
                Substitute.For<IHttpContextAccessor>(),
                Substitute.For<IUserClaimsPrincipalFactory<IdentityUser>>(),
                Options.Create(new IdentityOptions()),
                NullLogger<SignInManager<IdentityUser>>.Instance,
                Substitute.For<IAuthenticationSchemeProvider>(),
                Substitute.For<IUserConfirmation<IdentityUser>>());
            signIn.CanSignInAsync(Arg.Any<IdentityUser>()).Returns(true);
            signIn.CreateUserPrincipalAsync(Arg.Any<IdentityUser>()).Returns(call =>
            {
                var user = call.Arg<IdentityUser>();
                var identity = new ClaimsIdentity(IdentityConstants.ApplicationScheme);
                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
                identity.AddClaim(new Claim(ClaimTypes.Name, user.UserName));
                return new ClaimsPrincipal(identity);
            });
            return signIn;
        }

        private static IUrlHelper LocalUrl()
        {
            var url = Substitute.For<IUrlHelper>();
            url.IsLocalUrl(Arg.Any<string>()).Returns(call =>
            {
                var value = call.Arg<string>();
                return value.StartsWith('/') && !value.StartsWith("//");
            });
            return url;
        }
    }

    private sealed class TestController : SufiAccountController
    {
        public TestController(
            IOptions<SufiAuthenticationOptions> options,
            ILoginCompletionTokenStore tokenStore,
            SignInManager<IdentityUser> signInManager,
            IdentityUserManager userManager,
            IOptions<TenantSwitchOptions> tenantOptions,
            IAccountSecurityLogAppService securityLogAppService)
            : base(options, tokenStore, signInManager, userManager, tenantOptions, securityLogAppService)
        {
        }
    }

    private sealed class AmbientTenant : ICurrentTenant, ICurrentTenantAccessor
    {
        private readonly AsyncLocal<BasicTenantInfo?> _current = new();

        public BasicTenantInfo? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => Current?.TenantId;

        public string? Name => Current?.Name;

        public IDisposable Change(Guid? id, string? name = null)
        {
            var prior = Current;
            Current = new BasicTenantInfo(id, name);
            return new Reset(() => Current = prior);
        }

        private sealed class Reset : IDisposable
        {
            private readonly Action _undo;
            private bool _done;

            public Reset(Action undo) => _undo = undo;

            public void Dispose()
            {
                if (_done)
                {
                    return;
                }

                _done = true;
                _undo();
            }
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class AuthCapture
    {
        public ClaimsPrincipal? Principal { get; set; }
        public bool? Persistent { get; set; }
    }

    private sealed class RedirectCapture : ILoginTenantHostRedirect
    {
        public string? Url { get; set; }
        public int Calls { get; private set; }
        public Guid TenantId { get; private set; }

        public Task<string?> GetAbsoluteRedirectAsync(HttpContext httpContext, Guid tenantId, string localPath)
        {
            Calls++;
            TenantId = tenantId;
            return Task.FromResult(Url);
        }
    }

    private sealed class EmptySettings : ISettingProvider
    {
        public Task<string?> GetOrNullAsync(string name) => Task.FromResult<string?>(null);

        public Task<List<Volo.Abp.Settings.SettingValue>> GetAllAsync(string[] names) =>
            Task.FromResult(new List<Volo.Abp.Settings.SettingValue>());

        public Task<List<Volo.Abp.Settings.SettingValue>> GetAllAsync() =>
            Task.FromResult(new List<Volo.Abp.Settings.SettingValue>());
    }

    private sealed class RecordingAuthHandler : SignInAuthenticationHandler<AuthenticationSchemeOptions>
    {
        public RecordingAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());

        protected override Task HandleSignInAsync(ClaimsPrincipal user, AuthenticationProperties? properties)
        {
            var capture = Context.RequestServices.GetRequiredService<AuthCapture>();
            capture.Principal = user;
            capture.Persistent = properties?.IsPersistent;
            return Task.CompletedTask;
        }

        protected override Task HandleSignOutAsync(AuthenticationProperties? properties) => Task.CompletedTask;
    }
}
