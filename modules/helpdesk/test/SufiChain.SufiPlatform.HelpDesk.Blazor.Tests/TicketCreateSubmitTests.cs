using System.Collections.ObjectModel;
using System.ComponentModel;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketCreateSubmitTests : BunitContext
{
    private readonly ITicketAppService _tickets = Substitute.For<ITicketAppService>();

    public TicketCreateSubmitTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton<IPageLayout>(new PageLayoutStub());
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        Services.AddSingleton(messages);
        _tickets.CreateAsync(Arg.Any<CreateTicketInput>()).Returns(new TicketDto { Id = Guid.NewGuid() });
        Services.AddSingleton(_tickets);
        Services.AddTicketIssueTypes();
        this.AddAuthorization().SetAuthorized("agent");
    }

    [Fact]
    public void TicketCreate_TypeSubjectAndDescription_SubmitWithoutBlur_Creates()
    {
        var cut = RenderReady(new TicketIntakeProjectsDto { AllowNoProject = true }, new TicketIntakeProgressDto());

        cut.Find("input.sb-text-field__input").Input("Printer is down");
        cut.Find("textarea").Input("It stopped this morning");
        Submit(cut);

        cut.WaitForAssertion(() =>
            _tickets.Received(1).CreateAsync(Arg.Is<CreateTicketInput>(input =>
                input.Subject == "Printer is down" && input.Description == "It stopped this morning")));
    }

    [Fact]
    public void TicketCreate_EmptyDescription_SaysDescriptionRequired()
    {
        var cut = RenderReady(new TicketIntakeProjectsDto { AllowNoProject = true }, new TicketIntakeProgressDto());

        cut.Find("input.sb-text-field__input").Input("Printer is down");
        Submit(cut);

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(TicketingErrorCodes.TicketDescriptionRequired, cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain(TicketingErrorCodes.TicketSubjectRequired, cut.Markup, StringComparison.Ordinal);
        });
        _tickets.DidNotReceive().CreateAsync(Arg.Any<CreateTicketInput>());
    }

    [Fact]
    public void TicketCreate_IntakePending_SaysFinishIntake()
    {
        var projectId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var cut = RenderReady(
            new TicketIntakeProjectsDto
            {
                AllowNoProject = false,
                Projects = [new TicketIntakeProjectOptionDto { Id = projectId, Name = "Desk A" }]
            },
            new TicketIntakeProgressDto
            {
                IsActive = true,
                IsComplete = false,
                Prompt = "Which team?",
                StepKey = "team"
            });
        cut.WaitForAssertion(() =>
        {
            Assert.Contains(TicketingErrorCodes.IntakeRequired, cut.Markup, StringComparison.Ordinal);
            Assert.True(CreateButton(cut).HasAttribute("disabled"));
        });
        _tickets.DidNotReceive().CreateAsync(Arg.Any<CreateTicketInput>());
    }

    [Fact]
    public void TicketCreate_IntakeStartFailure_KeepsSubmitUsable()
    {
        var projectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var intake = Substitute.For<ITicketIntakeAppService>();
        intake.GetProjectsAsync().Returns(new TicketIntakeProjectsDto
        {
            AllowNoProject = false,
            Projects = [new TicketIntakeProjectOptionDto { Id = projectId, Name = "Desk A" }]
        });
        intake.StartAsync(Arg.Any<StartTicketIntakeInput>())
            .Returns<Task<TicketIntakeProgressDto>>(_ => throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound));
        Services.AddSingleton(intake);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<TicketCreate>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(TicketingErrorCodes.IntakeProjectNotFound, cut.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain(TicketingErrorCodes.IntakeRequired, cut.Markup, StringComparison.Ordinal);
            Assert.False(CreateButton(cut).HasAttribute("disabled"));
        });
    }

    [Fact]
    public void TicketCreate_SeveralProjects_RequiresAChoice()
    {
        var cut = RenderReady(
            new TicketIntakeProjectsDto
            {
                AllowNoProject = false,
                Projects =
                [
                    new TicketIntakeProjectOptionDto { Id = Guid.NewGuid(), Name = "Desk A" },
                    new TicketIntakeProjectOptionDto { Id = Guid.NewGuid(), Name = "Desk B" }
                ]
            },
            new TicketIntakeProgressDto());

        cut.Find("input.sb-text-field__input").Input("Printer is down");
        cut.Find("textarea").Input("It stopped this morning");
        Submit(cut);

        cut.WaitForAssertion(() =>
            Assert.Contains("Ticketing:ProjectRequired", cut.Markup, StringComparison.Ordinal));
        _tickets.DidNotReceive().CreateAsync(Arg.Any<CreateTicketInput>());
    }

    [Fact]
    public void TicketCreate_ProjectQuery_SelectsThatProjectAndItsStatus()
    {
        var deskA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
        var deskB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
        var cut = RenderReady(
            new TicketIntakeProjectsDto
            {
                AllowNoProject = false,
                Projects =
                [
                    new TicketIntakeProjectOptionDto { Id = deskA, Name = "Desk A", InitialStatusName = "New" },
                    new TicketIntakeProjectOptionDto { Id = deskB, Name = "Desk B", InitialStatusName = "Open" }
                ]
            },
            new TicketIntakeProgressDto(),
            deskB);

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Ticketing:InitialStatus", cut.Markup, StringComparison.Ordinal);
            Assert.Contains("Open", cut.Markup, StringComparison.Ordinal);
        });
        cut.Find("input.sb-text-field__input").Input("Printer is down");
        cut.Find("textarea").Input("It stopped this morning");
        Submit(cut);

        cut.WaitForAssertion(() =>
            _tickets.Received(1).CreateAsync(Arg.Is<CreateTicketInput>(input => input.ProjectId == deskB)));
    }

    private IRenderedComponent<TicketCreate> RenderReady(
        TicketIntakeProjectsDto projects,
        TicketIntakeProgressDto progress,
        Guid? projectId = null)
    {
        var intake = Substitute.For<ITicketIntakeAppService>();
        intake.GetProjectsAsync().Returns(projects);
        intake.StartAsync(Arg.Any<StartTicketIntakeInput>()).Returns(progress);
        Services.AddSingleton(intake);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        if (projectId is Guid selected && selected != Guid.Empty)
        {
            var navigation = ((IServiceProvider)Services).GetRequiredService<NavigationManager>();
            navigation.NavigateTo(navigation.GetUriWithQueryParameter("projectId", selected.ToString("D")));
        }

        return Render<TicketCreate>();
    }

    private static void Submit(IRenderedComponent<TicketCreate> cut)
    {
        cut.WaitForAssertion(() => Assert.False(CreateButton(cut).HasAttribute("disabled")));
        CreateButton(cut).Click();
    }

    private static AngleSharp.Dom.IElement CreateButton(IRenderedComponent<TicketCreate> cut) =>
        cut.FindAll("button").First(button => button.TextContent.Contains("Ticketing:CreateTicket", StringComparison.Ordinal));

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
