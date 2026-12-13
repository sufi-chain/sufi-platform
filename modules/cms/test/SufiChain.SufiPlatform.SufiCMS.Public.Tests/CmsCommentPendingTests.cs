using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Engagement;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

/// <summary>CMS-09. A submitted public comment says it is waiting for approval.</summary>
public class CmsCommentPendingTests : BunitContext
{
    private readonly IPublicEngagementAppService _engagement = Substitute.For<IPublicEngagementAppService>();

    public CmsCommentPendingTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
        var summary = new EngagementSummaryDto { IsEnabled = true, PageId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa") };
        _engagement.GetSummaryAsync(Arg.Any<Guid>()).Returns(summary);
        _engagement.AddCommentAsync(Arg.Any<CreateCommentDto>())
            .Returns(new PublicCommentDto { Id = Guid.NewGuid(), Body = "hello" });
        Services.AddSingleton(_engagement);
        Services.AddSingleton(new ChatMessageTimelineJsInterop(JSInterop.JSRuntime, NullLogger<ChatMessageTimelineJsInterop>.Instance));
        Services.AddSingleton(new ChatComposerJsInterop(JSInterop.JSRuntime, NullLogger<ChatComposerJsInterop>.Instance));
    }

    [Fact]
    public async Task AddComment_Success_ShowsPendingConfirmation()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<CmsEngagementPanel>(parameters => parameters.Add(panel => panel.PageId, Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")));
        await cut.WaitForAssertionAsync(() => Assert.Contains("Engagement.SubmitComment", cut.Markup, StringComparison.Ordinal));

        SetBody(cut.Instance, "hello");
        await cut.InvokeAsync(() => (Task)Add(cut.Instance).Invoke(cut.Instance, null)!);
        cut.Render();

        Assert.Contains("Engagement.CommentPendingApproval", cut.Markup, StringComparison.Ordinal);
        await _engagement.Received(1).AddCommentAsync(Arg.Is<CreateCommentDto>(input => input.Body == "hello"));
    }

    [Fact]
    public async Task AddComment_Empty_NoConfirmation()
    {
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var cut = Render<CmsEngagementPanel>(parameters => parameters.Add(panel => panel.PageId, Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")));
        await cut.WaitForAssertionAsync(() => Assert.Contains("Engagement.SubmitComment", cut.Markup, StringComparison.Ordinal));

        SetBody(cut.Instance, "   ");
        await cut.InvokeAsync(() => (Task)Add(cut.Instance).Invoke(cut.Instance, null)!);
        cut.Render();

        Assert.DoesNotContain("Engagement.CommentPendingApproval", cut.Markup, StringComparison.Ordinal);
        await _engagement.DidNotReceive().AddCommentAsync(Arg.Any<CreateCommentDto>());
    }

    private static void SetBody(CmsEngagementPanel panel, string body)
    {
        var property = typeof(CmsEngagementPanel).GetProperty("CommentBody", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        property!.SetValue(panel, body);
    }

    private static MethodInfo Add(CmsEngagementPanel panel) =>
        typeof(CmsEngagementPanel).GetMethod("AddCommentAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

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
