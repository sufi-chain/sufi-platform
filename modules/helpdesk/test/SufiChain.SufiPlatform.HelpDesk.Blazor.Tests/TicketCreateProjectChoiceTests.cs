using System.Collections.ObjectModel;
using System.ComponentModel;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketCreateProjectChoiceTests : BunitContext
{
    public TicketCreateProjectChoiceTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        Services.AddTicketIssueTypes();
        this.AddAuthorization().SetAuthorized("agent");
    }

    [Fact]
    public void TicketCreate_RestrictedUser_HidesNoProject_AndPreselectsGrantedProject()
    {
        var id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var gate = new TaskCompletionSource<TicketIntakeProjectsDto>();
        var intake = Substitute.For<ITicketIntakeAppService>();
        intake.GetProjectsAsync().Returns(gate.Task);
        intake.StartAsync(Arg.Any<StartTicketIntakeInput>())
            .Returns(new TicketIntakeProgressDto());
        Services.AddSingleton(intake);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketCreate>();

        cut.WaitForAssertion(() =>
        {
            var select = cut.Find("button[aria-haspopup='listbox']");
            Assert.True(select.HasAttribute("disabled"));
            Assert.Contains("Ticketing:ProjectsLoading", cut.Markup, StringComparison.Ordinal);
        });

        gate.SetResult(new TicketIntakeProjectsDto
        {
            AllowNoProject = false,
            Projects =
            [
                new TicketIntakeProjectOptionDto { Id = id, Name = "Desk A" }
            ]
        });

        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Find("button[aria-haspopup='listbox']").HasAttribute("disabled"));
            Assert.Contains("Desk A", cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Ticketing:NoProject", cut.Markup, StringComparison.Ordinal);
        });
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
