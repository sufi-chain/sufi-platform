using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using SufiChain.SufiBlazor.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.UI.Blazor.Browser;
using SufiChain.SufiPlatform.UI.Blazor.Circuit;
using SufiChain.SufiPlatform.UI.Blazor.Components.TenantSelector;
using SufiChain.SufiPlatform.UI.Blazor.Messages;
using SufiChain.SufiPlatform.UI.Blazor.Notifications;
using SufiChain.SufiPlatform.UI.Browser;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Users;
using Xunit;

namespace SufiChain.SufiPlatform.UI.Blazor.Tests;

public class UiBlazorReviewTests
{
    [Fact]
    public async Task MessageService_WorksWithoutACircuitId()
    {
        var service = new SufiBlazorMessageService(circuitIdAccessor: new NullBlazorCircuitIdAccessor());
        var shown = new List<string>();
        service.RegisterMessageHandler(request =>
        {
            shown.Add(request.Message);
            return Task.CompletedTask;
        });
        service.RegisterConfirmHandler(_ => Task.FromResult(true));

        await service.ErrorAsync("WASM failed");
        var confirmed = await service.ConfirmAsync("Continue?");

        shown.ShouldBe(new[] { "WASM failed" });
        confirmed.ShouldBeTrue();
    }

    [Fact]
    public async Task MessageService_DrainsFallbackQueueWhenTheCircuitAppears()
    {
        var circuit = new MutableCircuit();
        var service = new SufiBlazorMessageService(circuitIdAccessor: circuit);
        var shown = new List<string>();

        await service.ErrorAsync("queued during prerender");
        circuit.CurrentCircuitId = "c1";
        service.RegisterMessageHandler(request =>
        {
            shown.Add(request.Message);
            return Task.CompletedTask;
        });

        shown.ShouldBe(new[] { "queued during prerender" });
    }

    [Fact]
    public async Task CookieService_KeepsSlashPathsAndEscapesQuotes()
    {
        var js = new RecordingCookieJsRuntime();
        var cookies = new BrowserCookieService(js);

        await cookies.SetAsync("tenant", "a'b", new CookieOptions
        {
            Path = "/panel",
            Domain = "example.com",
            SameSite = CookieSameSiteMode.None
        });

        js.LastCookieAssignment.ShouldNotBeNull();
        js.LastCookieAssignment.ShouldContain("path=/panel");
        js.LastCookieAssignment.ShouldContain("domain=example.com");
        js.LastCookieAssignment.ShouldContain("samesite=none");
        js.LastCookieAssignment.ShouldContain("secure");
        js.LastCookieAssignment.ShouldContain("tenant=a%27b");
        js.LastEval.ShouldNotContain("document.cookie = 'tenant=a'b");
    }

    [Fact]
    public async Task NotificationService_ReturnsAStableSnapshot()
    {
        var service = new SufiBlazorNotificationService(Substitute.For<IJSRuntime>());
        await service.InfoAsync("one");
        await service.WarnAsync("two");

        var snapshot = service.GetNotifications();
        snapshot.Count.ShouldBe(2);

        service.RemoveNotification(snapshot[0]);
        service.GetNotifications().Count.ShouldBe(1);
        snapshot.Count.ShouldBe(2);
    }

    [Fact]
    public async Task CrudPage_SearchFromLaterPageReloadsTheFirstPage()
    {
        await using var context = new BunitContext();
        RegisterCrudServices(context.Services);
        var cut = context.Render<CrudProbe>();

        cut.Instance.SetCurrentPage(3);
        await cut.Instance.SearchAsync();

        cut.Instance.LastSkipCount.ShouldBe(0);
        cut.Instance.GetCurrentPage().ShouldBe(1);
        cut.Instance.LoadCount.ShouldBe(1);
    }

    [Fact]
    public async Task CrudPage_NullPolicyLeavesCreateGranted()
    {
        await using var context = new BunitContext();
        RegisterCrudServices(context.Services);
        var cut = context.Render<CrudProbe>();

        cut.WaitForAssertion(() => cut.Instance.HasCreatePermission.ShouldBeTrue());
        cut.Instance.HasUpdatePermission.ShouldBeTrue();
        cut.Instance.HasDeletePermission.ShouldBeTrue();
    }

    [Fact]
    public void TenantSelector_InlineListLoadsWithoutOpeningADialog()
    {
        using var context = new BunitContext();
        var lookup = new RecordingTenantLookup();
        RegisterTenantSelectorServices(context.Services, lookup);

        context.Render<SufiTenantSelector>(parameters => parameters
            .Add(component => component.Mode, "SelectFromList")
            .Add(component => component.RenderMode, TenantSelectorRenderMode.Inline));

        lookup.Calls.ShouldBe(1);
        lookup.LastSkipCount.ShouldBe(0);
    }

    private static void RegisterCrudServices(IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationService>(new AllowAllAuthorizationService());
        services.AddSingleton<IUserExceptionInformer>(Substitute.For<IUserExceptionInformer>());
        services.AddSingleton<IStringLocalizerFactory>(Substitute.For<IStringLocalizerFactory>());
    }

    private static void RegisterTenantSelectorServices(IServiceCollection services, ITenantLookupService lookup)
    {
        services.AddSingleton(lookup);
        services.AddSingleton<ITenantSwitchService>(Substitute.For<ITenantSwitchService>());
        services.AddSingleton<IUserExceptionInformer>(Substitute.For<IUserExceptionInformer>());
        services.AddSingleton<IStringLocalizerFactory>(CreateLocalizerFactory());
        services.AddSingleton<IAuthorizationService>(new AllowAllAuthorizationService());
        services.AddSingleton<ICurrentUserAccessor>(Substitute.For<ICurrentUserAccessor>());
        services.AddSingleton(Substitute.For<SufiChain.SufiPlatform.UI.MultiTenancy.ICurrentTenant>());
        var blazorLocalizer = Substitute.For<IStringLocalizer<SufiBlazorResource>>();
        blazorLocalizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
        services.AddSingleton(blazorLocalizer);
    }

    private static IStringLocalizerFactory CreateLocalizerFactory()
    {
        var localizer = Substitute.For<IStringLocalizer>();
        localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
        var factory = Substitute.For<IStringLocalizerFactory>();
        factory.Create(Arg.Any<Type>()).Returns(localizer);
        return factory;
    }

    private sealed class MutableCircuit : IBlazorCircuitIdAccessor
    {
        public string? CurrentCircuitId { get; set; }
    }

    private sealed class RecordingCookieJsRuntime : IJSRuntime
    {
        public string? LastEval { get; private set; }
        public string? LastCookieAssignment { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Capture(identifier, args);
            return ValueTask.FromResult(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);

        public ValueTask InvokeAsync(string identifier, object?[]? args)
        {
            Capture(identifier, args);
            return ValueTask.CompletedTask;
        }

        public ValueTask InvokeAsync(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync(identifier, args);

        private void Capture(string identifier, object?[]? args)
        {
            if (identifier != "eval" || args is not { Length: > 0 } || args[0] is not string script)
            {
                return;
            }

            LastEval = script;
            const string prefix = "document.cookie = '";
            if (script.StartsWith(prefix, StringComparison.Ordinal) && script.EndsWith('\''))
            {
                LastCookieAssignment = script[prefix.Length..^1];
            }
        }
    }

    private sealed class RecordingTenantLookup : ITenantLookupService
    {
        public int Calls { get; private set; }
        public int LastSkipCount { get; private set; }

        public Task<TenantLookupResult> GetListAsync(string? filter, int skipCount, int maxResultCount)
        {
            Calls++;
            LastSkipCount = skipCount;
            return Task.FromResult(new TenantLookupResult
            {
                Items = [new TenantLookupItemDto { Id = Guid.NewGuid(), Name = "Acme" }],
                TotalCount = 1
            });
        }
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(AuthorizationResult.Success());
    }

    public sealed class CrudProbe : SufiCrudPageBase<CrudItem, Guid>
    {
        public int LoadCount { get; private set; }
        public int LastSkipCount { get; private set; } = -1;

        public Task SearchAsync() => SearchEntitiesAsync();

        public void SetCurrentPage(int page) => CurrentPage = page;

        public int GetCurrentPage() => CurrentPage;

        protected override Task<(IReadOnlyList<CrudItem> Items, int TotalCount)> GetEntitiesAsync(
            int skipCount,
            int maxResultCount,
            string? sorting)
        {
            LoadCount++;
            LastSkipCount = skipCount;
            return Task.FromResult<(IReadOnlyList<CrudItem>, int)>(([new CrudItem()], 1));
        }

        protected override Task<CrudItem> GetEntityAsync(Guid id) => Task.FromResult(new CrudItem { Id = id });

        protected override Task<CrudItem> CreateEntityAsync(CrudItem input) => Task.FromResult(input);

        protected override Task<CrudItem> UpdateEntityAsync(Guid id, CrudItem input) => Task.FromResult(input);

        protected override Task DeleteEntityAsync(Guid id) => Task.CompletedTask;
    }

    public sealed class CrudItem
    {
        public Guid Id { get; set; }
    }
}
