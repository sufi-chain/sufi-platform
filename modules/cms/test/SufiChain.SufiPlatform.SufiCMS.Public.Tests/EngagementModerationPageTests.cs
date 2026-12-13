using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using SufiChain.SufiPlatform.SufiCMS.PendingActions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using SufiChain.SufiPlatform.SufiCom.Chat.Composer;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.PageToolbars;
using Volo.Abp.Features;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>CMS-09. The moderation page can show an approved comment and its delete action.</summary>
public class EngagementModerationPageTests : BunitContext
{
    private readonly IEngagementModerationAppService _moderation = Substitute.For<IEngagementModerationAppService>();
    private bool _engagementOn = true;

    public EngagementModerationPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        Services.AddSingleton(clock);
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        Services.AddSingleton(_moderation);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(_ => Task.FromResult(_engagementOn));
        Services.AddSingleton(features);
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(Substitute.For<IPageLayout>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton(Substitute.For<IPageAppService>());
        Services.AddSingleton(new CmsStyleReviewSession());
        Services.AddSingleton(Factory());
        Services.AddSingleton(new ChatMessageTimelineJsInterop(JSInterop.JSRuntime, NullLogger<ChatMessageTimelineJsInterop>.Instance));
        _moderation.GetCommentsAsync(Arg.Any<GetCommentsInput>()).Returns(call =>
        {
            var input = call.Arg<GetCommentsInput>();
            if (input.Status != CommentStatus.Approved)
            {
                return new SufiChain.SufiPlatform.Application.Dtos.PagedResultDto<CommentDto>(0, []);
            }

            return new SufiChain.SufiPlatform.Application.Dtos.PagedResultDto<CommentDto>(1,
            [
                new CommentDto
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Body = "approved body",
                    AuthorName = "Ada",
                    Status = CommentStatus.Approved,
                    CreationTime = new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc)
                }
            ]);
        });
    }

    [Fact]
    public async Task Moderation_FilterApproved_ShowsDelete()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<EngagementModerationPage>();
        await cut.WaitForAssertionAsync(() => Assert.Contains("Engagement.NoPendingComments", cut.Markup, StringComparison.Ordinal));

        var filter = typeof(EngagementModerationPage).GetProperty("StatusFilter", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        filter!.SetValue(cut.Instance, "Approved");
        var load = typeof(EngagementModerationPage).GetMethod("LoadAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await cut.InvokeAsync(async () => await (Task)load.Invoke(cut.Instance, null)!);
        cut.Render();

        Assert.Contains("approved body", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Engagement.Delete", cut.Markup, StringComparison.Ordinal);
        await _moderation.Received().GetCommentsAsync(Arg.Is<GetCommentsInput>(input => input.Status == CommentStatus.Approved));
    }

    [Fact]
    public async Task EngagementPage_FeatureOff_ShowsFeatureDisabledState()
    {
        _engagementOn = false;
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<EngagementModerationPage>();
        await cut.WaitForAssertionAsync(() => Assert.Contains("CMS:EngagementDisabled", cut.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("Engagement.Moderation", cut.Markup, StringComparison.Ordinal);
        await _moderation.DidNotReceive().GetCommentsAsync(Arg.Any<GetCommentsInput>());
    }

    private static CmsHooshvareConversationFactory Factory()
    {
        var resolver = Substitute.For<ISufiCMSHooshvareResolver>();
        resolver.ResolveRuntimeIdAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Guid>(_ => throw new InvalidOperationException("unavailable"));
        return new CmsHooshvareConversationFactory(
            Substitute.For<IHooshvareRuntimeAppService>(),
            resolver,
            Substitute.For<IHooshvareCatalogAppService>(),
            Substitute.For<IChatComposerCapabilitiesAppService>(),
            Substitute.For<IChatSessionAppService>(),
            Substitute.For<IChatMessageAppService>(),
            Substitute.For<ICmsPendingActionAppService>(),
            Substitute.For<IChatHubClientService>(),
            Substitute.For<ICurrentUser>(),
            NullLogger<CmsHooshvareConversation>.Instance);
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
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] => new(name, name, resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
