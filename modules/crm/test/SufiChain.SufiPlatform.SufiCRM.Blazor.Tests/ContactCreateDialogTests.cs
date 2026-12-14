using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.UI.Messages;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

/// <summary>CRM-01. The contact dialog closes before the saved toast, and the email field explains its format.</summary>
public class ContactCreateDialogTests : BunitContext
{
    public ContactCreateDialogTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, KeyLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new KeyLocalizer<SufiBlazorResource>());
    }

    [Fact]
    public async Task CreateContact_Success_ClosesDialogThenToasts()
    {
        var contacts = Substitute.For<IContactAppService>();
        contacts.CreateAsync(Arg.Any<CreateUpdateContactDto>())
            .Returns(new ContactDto { DisplayName = "Ada" });
        ContactCreateEditModal? modal = null;
        var openAtToast = true;
        var messages = Messages();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(_ =>
            {
                openAtToast = modal!.Open;
                return Task.CompletedTask;
            });
        Services.AddSingleton(contacts);
        Services.AddSingleton(messages);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ContactCreateEditModal>(parameters => parameters.Add(component => component.Open, true));
        modal = cut.Instance;
        cut.Instance.ShowForCreate();
        Model(cut.Instance).DisplayName = "Ada";
        Model(cut.Instance).Email = "ada@example.com";

        await cut.InvokeAsync(() => (Task)Save(cut.Instance).Invoke(cut.Instance, null)!);

        Assert.False(openAtToast);
        Assert.False(cut.Instance.Open);
        await contacts.Received(1).CreateAsync(Arg.Any<CreateUpdateContactDto>());
    }

    [Fact]
    public async Task CreateContact_Failure_KeepsDialogOpen()
    {
        var contacts = Substitute.For<IContactAppService>();
        contacts.CreateAsync(Arg.Any<CreateUpdateContactDto>())
            .Returns<Task<ContactDto>>(_ => throw new InvalidOperationException("save failed"));
        var messages = Messages();
        Services.AddSingleton(contacts);
        Services.AddSingleton(messages);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ContactCreateEditModal>(parameters => parameters.Add(component => component.Open, true));
        cut.Instance.ShowForCreate();
        Model(cut.Instance).DisplayName = "Ada";

        await cut.InvokeAsync(() => (Task)Save(cut.Instance).Invoke(cut.Instance, null)!);

        Assert.True(cut.Instance.Open);
        await messages.DidNotReceive().SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>());
    }

    [Fact]
    public void EmailField_ShowsFormatHint()
    {
        Services.AddSingleton(Substitute.For<IContactAppService>());
        Services.AddSingleton(Messages());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ContactCreateEditModal>(parameters => parameters.Add(component => component.Open, true));

        Assert.Contains("EmailFormatHint", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidEmail_ShowsLocalizedError()
    {
        var contacts = Substitute.For<IContactAppService>();
        Services.AddSingleton(contacts);
        Services.AddSingleton(Messages());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ContactCreateEditModal>(parameters => parameters.Add(component => component.Open, true));
        cut.Instance.ShowForCreate();
        Model(cut.Instance).DisplayName = "Ada";
        Model(cut.Instance).Email = "not-an-email";

        await cut.InvokeAsync(() => (Task)Save(cut.Instance).Invoke(cut.Instance, null)!);
        cut.Render();

        Assert.Contains("InvalidEmail", cut.Markup, StringComparison.Ordinal);
        await contacts.DidNotReceive().CreateAsync(Arg.Any<CreateUpdateContactDto>());
        Assert.True(cut.Instance.Open);
    }

    [Fact]
    public async Task InvalidPhone_ShowsLocalizedError()
    {
        var contacts = Substitute.For<IContactAppService>();
        Services.AddSingleton(contacts);
        Services.AddSingleton(Messages());
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var cut = Render<ContactCreateEditModal>(parameters => parameters.Add(component => component.Open, true));
        cut.Instance.ShowForCreate();
        Model(cut.Instance).DisplayName = "Ada";
        Model(cut.Instance).PhoneNumber = "er";

        await cut.InvokeAsync(() => (Task)Save(cut.Instance).Invoke(cut.Instance, null)!);
        cut.Render();

        Assert.Contains("InvalidPhone", cut.Markup, StringComparison.Ordinal);
        await contacts.DidNotReceive().CreateAsync(Arg.Any<CreateUpdateContactDto>());
        Assert.True(cut.Instance.Open);
    }

    private static CreateUpdateContactDto Model(ContactCreateEditModal modal) =>
        (CreateUpdateContactDto)typeof(ContactCreateEditModal)
            .GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(modal)!;

    private static MethodInfo Save(ContactCreateEditModal modal) =>
        typeof(ContactCreateEditModal).GetMethod("SaveAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static IUiMessageService Messages()
    {
        var messages = Substitute.For<IUiMessageService>();
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(false);
        return messages;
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
