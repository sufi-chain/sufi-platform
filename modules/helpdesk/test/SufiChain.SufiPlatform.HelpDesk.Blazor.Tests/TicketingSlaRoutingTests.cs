using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Calendar.Availability;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.ProjectSettings;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Routing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// HDT-10 / QA §13.116. SLA policies offer work calendars, routing labels name and order,
/// and the ticket page shows the routed team. Delete confirm is unchanged: V172 has not landed.
/// </summary>
public class TicketingSlaRoutingTests : BunitContext
{
    public TicketingSlaRoutingTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        this.AddAuthorization();
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        var authorization = new GrantingAuthorizationService(
            TicketingPermissions.ManageSla,
            TicketingPermissions.ManageRouting);
        Services.AddSingleton<IAuthorizationService>(authorization);
        Services.AddSingleton<IAbpAuthorizationService>(authorization);
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(true);
        Services.AddSingleton(messages);
        Services.AddTicketDetailCollaboration();
    }

    [Fact]
    public void SlaTab_NewPolicy_PreselectsWorkCalendar_SavesWithoutError()
    {
        var projectId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var calendarId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var policies = Substitute.For<ISlaPolicyAppService>();
        policies.GetListAsync(Arg.Any<GetSlaPoliciesInput>())
            .Returns(new PagedResultDto<SlaPolicyDto>(0, []));
        policies.CreateAsync(Arg.Any<CreateSlaPolicyDto>()).Returns(new SlaPolicyDto());
        Services.AddSingleton(policies);
        var calendars = Substitute.For<IAvailabilityCalendarAppService>();
        calendars.GetLookupAsync(CalendarKind.Default).Returns(new ListResultDto<CalendarLookupDto>(
        [
            new CalendarLookupDto { Id = calendarId, Name = "Desk hours", Kind = CalendarKind.Default, IsDefault = true }
        ]));
        calendars.GetLookupAsync(CalendarKind.Public).Returns(new ListResultDto<CalendarLookupDto>([]));
        calendars.GetDefaultAsync(CalendarKind.Default).Returns(new CalendarDto { Id = calendarId, Name = "Desk hours" });
        Services.AddSingleton(calendars);

        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<TicketingSlaPoliciesTab>(parameters => parameters.Add(component => component.ProjectId, projectId));
        OpenCreate(cut);

        cut.WaitForAssertion(() => Assert.Contains("Desk hours", cut.Markup, StringComparison.Ordinal));
        cut.Find("input.sb-text-field__input").Input("Business hours");
        cut.FindAll("button").First(button => button.TextContent.Contains("Save", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
            policies.Received().CreateAsync(Arg.Is<CreateSlaPolicyDto>(input => input.CalendarId == calendarId)));
        Assert.DoesNotContain("Ticketing:SlaCalendarRequired", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void SlaTab_NoCalendar_ShowsRequiredMessage()
    {
        var projectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var policies = Substitute.For<ISlaPolicyAppService>();
        policies.GetListAsync(Arg.Any<GetSlaPoliciesInput>())
            .Returns(new PagedResultDto<SlaPolicyDto>(0, []));
        Services.AddSingleton(policies);
        var calendars = Substitute.For<IAvailabilityCalendarAppService>();
        calendars.GetLookupAsync(Arg.Any<CalendarKind?>()).Returns(new ListResultDto<CalendarLookupDto>([]));
        calendars.GetDefaultAsync(Arg.Any<CalendarKind>()).Returns((CalendarDto?)null);
        Services.AddSingleton(calendars);

        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<TicketingSlaPoliciesTab>(parameters => parameters.Add(component => component.ProjectId, projectId));
        OpenCreate(cut);
        cut.FindAll("button").First(button => button.TextContent.Contains("Save", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
            Assert.Contains("Ticketing:SlaCalendarRequired", cut.Markup, StringComparison.Ordinal));
        policies.DidNotReceive().CreateAsync(Arg.Any<CreateSlaPolicyDto>());
    }

    [Fact]
    public void RoutingTab_Labels_NameAndOrder()
    {
        var projectId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        var rules = Substitute.For<IRoutingRuleAppService>();
        rules.GetListAsync(Arg.Any<GetRoutingRulesInput>()).Returns(new PagedResultDto<RoutingRuleDto>(1,
        [
            new RoutingRuleDto
            {
                Id = Guid.NewGuid(),
                Name = "Billing",
                OrganizationUnitId = Guid.NewGuid(),
                Order = 1
            }
        ]));
        Services.AddSingleton(rules);

        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<TicketingRoutingRulesTab>(parameters => parameters.Add(component => component.ProjectId, projectId));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Ticketing:RuleName", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:RuleOrder", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:Category", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:RequiredRole", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:RoutingKeywordsOnPriorityRules", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Ticketing:Subject", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Ticketing:Priority", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void TicketDetail_ShowsRoutedTeam()
    {
        var ticketId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        var teamId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        var tickets = Substitute.For<ITicketAppService>();
        tickets.GetAsync(ticketId).Returns(new TicketDto
        {
            Id = ticketId,
            Number = "HD-20",
            Subject = "Printer is down",
            Description = "It stopped",
            OrganizationUnitId = teamId,
            OrganizationUnitName = "Support desk"
        });
        Services.AddSingleton(tickets);
        var comments = Substitute.For<ITicketCommentAppService>();
        comments.GetListAsync(ticketId).Returns([]);
        Services.AddSingleton(comments);
        var timeline = Substitute.For<ITicketTimelineAppService>();
        timeline.GetListAsync(ticketId).Returns([]);
        Services.AddSingleton(timeline);
        Services.AddSingleton(new ChatMessageTimelineJsInterop(
            JSInterop.JSRuntime,
            NullLogger<ChatMessageTimelineJsInterop>.Instance));

        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<TicketDetail>(parameters => parameters.Add(component => component.TicketId, ticketId));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Ticketing:Team", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("SelectOrganizationUnit", cut.Markup, StringComparison.Ordinal);
        });
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;

        public Guid? Id => null;

        public string? Name => null;

        public IDisposable Change(Guid? id, string? name = null) => new Noop();

        private sealed class Noop : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private static void OpenCreate(IRenderedComponent<TicketingSlaPoliciesTab> cut)
    {
        cut.WaitForAssertion(() => Assert.Contains("Ticketing:SlaEmptyTitle", cut.Markup, StringComparison.Ordinal));
        var open = typeof(TicketingSlaPoliciesTab).GetMethod("OpenCreateAsync", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("OpenCreateAsync was not found.");
        var task = (Task)open.Invoke(cut.Instance, null)!;
        task.GetAwaiter().GetResult();
        cut.Render();
    }

    private sealed class PageLayoutStub : IPageLayout
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string? Title { get; set; }

        public string? Subtitle { get; set; }

        public ObservableCollection<BreadcrumbItem> BreadcrumbItems { get; } = new();

        public ObservableCollection<PageToolbarItem> ToolbarItems { get; } = new();

        public object? ToolbarContent { get; set; }

        public void Reset()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => KeyLocalizer.Instance;

        public IStringLocalizer Create(string baseName, string location) => KeyLocalizer.Instance;
    }

    private sealed class KeyLocalizer : IStringLocalizer
    {
        public static readonly KeyLocalizer Instance = new();

        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name, resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, name, resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
