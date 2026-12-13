using System.Collections.ObjectModel;
using System.ComponentModel;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketListProjectFilterTests : BunitContext
{
    private readonly ITicketAppService _tickets = Substitute.For<ITicketAppService>();

    public TicketListProjectFilterTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton<ICurrentTenant>(new HostTenant());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(false);
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        Services.AddSingleton(_tickets);
        var workflows = Substitute.For<ITicketWorkflowAppService>();
        workflows.GetStatusOptionsAsync().Returns(
        [
            new TicketWorkflowStatusOptionDto
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "TicketStatus:New"
            }
        ]);
        Services.AddSingleton(workflows);
        Services.AddTicketListCollaboration();
        this.AddAuthorization().SetAuthorized("agent");
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    [Fact]
    public void TicketList_ProjectFilter_ListsOnlyOptionsFromService()
    {
        var desk = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Stub(new TicketProjectFilterOptionsDto
        {
            AllowNoProject = false,
            Projects = [new TicketProjectFilterOptionDto { Id = desk, Name = "Desk A" }]
        }, []);

        var cut = Render<TicketList>();
        ProjectSelect(cut).QuerySelector("button.sb-select-trigger__main")!.Click();

        cut.WaitForAssertion(() =>
        {
            var text = string.Join('\n', ProjectSelect(cut).QuerySelectorAll("[role='option']").Select(option => option.TextContent));
            Assert.Contains("Desk A", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Desk B", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Ticketing:NoProject", text, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void TicketList_SelectProject_SendsProjectId()
    {
        var desk = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Stub(new TicketProjectFilterOptionsDto
        {
            AllowNoProject = true,
            Projects = [new TicketProjectFilterOptionDto { Id = desk, Name = "Desk A" }]
        }, [Row("HD-1", desk, "Desk A", missing: false)]);

        var cut = Render<TicketList>();
        ProjectSelect(cut).QuerySelector("button.sb-select-trigger__main")!.Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(ProjectSelect(cut).QuerySelectorAll("[role='option']")));
        ProjectSelect(cut).QuerySelectorAll("[role='option']")
            .First(option => option.TextContent.Contains("Desk A", StringComparison.Ordinal))
            .Click();
        cut.FindAll("button").First(button => button.TextContent.Contains("ApplyFilters", StringComparison.Ordinal)).Click();

        cut.WaitForAssertion(() =>
            _tickets.Received().GetListAsync(Arg.Is<GetTicketsInput>(input => input.ProjectId == desk && !input.NoProjectOnly)));
    }

    [Fact]
    public void TicketList_NumberFilter_DoesNotMatchSubject()
    {
        Stub(new TicketProjectFilterOptionsDto { AllowNoProject = true }, []);

        var cut = Render<TicketList>();
        ApplyColumnFilter(cut, "Ticketing:TicketNumber", "HD-20");

        cut.WaitForAssertion(() =>
            _tickets.Received().GetListAsync(Arg.Is<GetTicketsInput>(input =>
                input.Number == "HD-20" && input.Keyword != "HD-20")), TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void TicketList_CreationTimeColumn_NotFilterableOrApplied()
    {
        Stub(new TicketProjectFilterOptionsDto { AllowNoProject = true }, []);

        var cut = Render<TicketList>();

        Assert.Empty(cut.FindAll("#sb-dg-filter-CreationTime"));
    }

    [Fact]
    public void TicketList_GridStatus_AndPanelStatus_StayInSync()
    {
        Stub(new TicketProjectFilterOptionsDto { AllowNoProject = true }, []);

        var cut = Render<TicketList>();
        ApplyColumnFilter(cut, "Ticketing:Status", "11111111-1111-1111-1111-111111111111");

        cut.WaitForAssertion(() =>
        {
            var panel = cut.FindAll(".sb-select-anchor").First(item =>
                item.QuerySelector("label")?.TextContent.Contains("Ticketing:Status", StringComparison.Ordinal) == true);
            Assert.Contains("TicketStatus:New", panel.TextContent, StringComparison.Ordinal);
            _tickets.Received().GetListAsync(Arg.Is<GetTicketsInput>(input => input.WorkflowStatusIds != null && input.WorkflowStatusIds.Contains(Guid.Parse("11111111-1111-1111-1111-111111111111"))));
        });
    }

    [Fact]
    public void TicketList_ShowsProjectColumn()
    {
        var desk = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var removed = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        Stub(
            new TicketProjectFilterOptionsDto { AllowNoProject = true },
            [
                Row("HD-1", desk, "Desk A", missing: false),
                Row("HD-2", removed, null, missing: true),
                Row("HD-3", null, null, missing: false)
            ]);

        var cut = Render<TicketList>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Ticketing:Project", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Desk A", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:DeletedProject", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Ticketing:NoProject", cut.Markup, StringComparison.Ordinal);
        });
    }

    private static void ApplyColumnFilter(IRenderedComponent<TicketList> cut, string headerKey, string value)
    {
        var header = cut.FindAll("th").First(cell =>
            cell.TextContent.Contains(headerKey, StringComparison.Ordinal));
        header.QuerySelector("button.sb-filter-menu__trigger")!.Click();
        var menu = cut.Find(".sb-filter-menu--open");
        menu.QuerySelector("input.sb-filter-menu__input")!.Change(value);
        menu.QuerySelectorAll("button").First(button =>
            button.TextContent.Contains("Apply", StringComparison.Ordinal)).Click();
    }

    private static AngleSharp.Dom.IElement ProjectSelect(IRenderedComponent<TicketList> cut) =>
        cut.FindAll(".sb-select-anchor").First(item =>
            item.QuerySelector("label")?.TextContent.Contains("Ticketing:Project", StringComparison.Ordinal) == true);

    private void Stub(TicketProjectFilterOptionsDto options, List<TicketListDto> rows)
    {
        _tickets.GetProjectFilterOptionsAsync().Returns(options);
        _tickets.GetListAsync(Arg.Any<GetTicketsInput>())
            .Returns(new PagedResultDto<TicketListDto>(rows.Count, rows));
    }

    private static TicketListDto Row(string number, Guid? projectId, string? name, bool missing) =>
        new()
        {
            Id = Guid.NewGuid(),
            Number = number,
            Subject = "Support request",
            ProjectId = projectId,
            ProjectName = name,
            ProjectMissing = missing
        };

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
