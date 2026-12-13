using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using NSubstitute;
using SufiChain.SufiBlazor.Localization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using ContactsPage = SufiChain.SufiPlatform.SufiCRM.Contacts.Pages.Contacts;
using SufiChain.SufiPlatform.UI.Alerts;
using SufiChain.SufiPlatform.UI.BlockUi;
using SufiChain.SufiPlatform.UI.Branding;
using SufiChain.SufiPlatform.UI.ExceptionHandling;
using SufiChain.SufiPlatform.UI.Layout;
using SufiChain.SufiPlatform.UI.Messages;
using SufiChain.SufiPlatform.UI.MultiTenancy;
using SufiChain.SufiPlatform.UI.Notifications;
using SufiChain.SufiPlatform.UI.PageToolbars;
using SufiChain.SufiPlatform.UI.Progression;
using SufiChain.SufiPlatform.UI.Users;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

/// <summary>CRM-09. Send and resend name the recipient and the channel, and cancel sends nothing.</summary>
public class ContactInvitationConfirmTests : BunitContext
{
    private const string Recipient = "qa-stage@sufichain.com";

    public ContactInvitationConfirmTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddSingleton<IStringLocalizerFactory, ArgumentLocalizerFactory>();
        Services.AddSingleton<IStringLocalizer<SufiBlazorResource>>(new ArgumentLocalizer<SufiBlazorResource>());
    }

    [Fact]
    public async Task ContactsGrid_SendInvitation_AsksConfirm_ShowsRecipient()
    {
        var contacts = ContactsService();
        var settings = Settings("Email");
        string? asked = null;
        var messages = Messages(confirm: true, captured => asked = captured);
        RegisterShell(contacts, settings, messages);

        var cut = Render<ContactsPage>();
        await Invoke(cut.Instance, "SendInvitationAsync", Sample());

        Assert.NotNull(asked);
        Assert.Contains(Recipient, asked, StringComparison.Ordinal);
        Assert.Contains("Channel.Email", asked, StringComparison.Ordinal);
        await contacts.Received(1).SendInvitationAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task ContactsGrid_SendInvitation_MissingDestination_DoesNotConfirm()
    {
        var contacts = ContactsService();
        var settings = Substitute.For<IContactInvitationSettingsAppService>();
        settings.GetAsync().Returns(new ContactInvitationSettingsDto
        {
            Channels = "Email",
            Enabled = true,
            AcceptUrlTemplate = "/support/chat?invitation={InvitationToken}",
            PublicChatUrlTemplate = null
        });
        var messages = Messages(confirm: true, _ => { });
        RegisterShell(contacts, settings, messages);

        var cut = Render<ContactsPage>();
        await Invoke(cut.Instance, "SendInvitationAsync", Sample());

        await messages.DidNotReceive().ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>());
        await contacts.DidNotReceive().SendInvitationAsync(Arg.Any<Guid>());
        await messages.Received(1).ErrorAsync(
            Arg.Is<string>(text => text.Contains("InvitationPublicOriginMissing", StringComparison.Ordinal)),
            Arg.Any<string?>(),
            Arg.Any<Action<UiMessageOptions>?>());
        Assert.Contains("settings", cut.Services.GetRequiredService<NavigationManager>().Uri, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ContactsGrid_SendInvitation_Cancel_DoesNotCallService()
    {
        var contacts = ContactsService();
        var settings = Settings("Email");
        var messages = Messages(confirm: false, _ => { });
        RegisterShell(contacts, settings, messages);

        var cut = Render<ContactsPage>();
        await Invoke(cut.Instance, "SendInvitationAsync", Sample());

        await contacts.DidNotReceive().SendInvitationAsync(Arg.Any<Guid>());
    }

    [Fact]
    public void InvitationDialog_NotInvited_ShowsRecipientAndChannel()
    {
        var contacts = ContactsService();
        var settings = Settings("Email");
        RegisterShell(contacts, settings, Messages(confirm: true, _ => { }));

        var cut = Render<ContactInvitationDialog>(parameters => parameters.Add(component => component.Open, true));
        cut.Instance.Show(Sample());
        cut.Render();

        Assert.Contains(Recipient, cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Channel.Email", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("NotInvited", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvitationDialog_Resend_AsksConfirm()
    {
        var contacts = ContactsService();
        var settings = Settings("Email");
        string? asked = null;
        var messages = Messages(confirm: true, captured => asked = captured);
        RegisterShell(contacts, settings, messages);

        var contact = Sample();
        contact.InvitationShortUrl = "https://links.example/invite";
        var cut = Render<ContactInvitationDialog>(parameters => parameters.Add(component => component.Open, true));
        cut.Instance.Show(contact);

        await Invoke(cut.Instance, "ResendAsync");

        Assert.NotNull(asked);
        Assert.Contains(Recipient, asked, StringComparison.Ordinal);
        Assert.Contains("Channel.Email", asked, StringComparison.Ordinal);
        await contacts.Received(1).ResendInvitationAsync(contact.Id);
    }

    private void RegisterShell(
        IContactAppService contacts,
        IContactInvitationSettingsAppService settings,
        IUiMessageService messages)
    {
        Services.AddSingleton(Substitute.For<ICurrentTenant>());
        Services.AddSingleton(Substitute.For<ICurrentUserAccessor>());
        Services.AddSingleton(messages);
        Services.AddSingleton(Substitute.For<IUiNotificationService>());
        Services.AddSingleton(Substitute.For<IAlertManager>());
        Services.AddSingleton(Substitute.For<IBlockUiService>());
        Services.AddSingleton(Substitute.For<IUiPageProgressService>());
        Services.AddSingleton(Substitute.For<IUserExceptionInformer>());
        Services.AddSingleton(Substitute.For<IPageToolbarManager>());
        Services.AddSingleton(Substitute.For<IPageLayout>());
        var branding = Substitute.For<IBrandingProvider>();
        branding.AppName.Returns("Sufi");
        Services.AddSingleton(branding);
        Services.AddSingleton(contacts);
        Services.AddSingleton(settings);
        this.AddAuthorization();
        var granting = new GrantingAuthorizationService();
        Services.AddSingleton<IAuthorizationService>(granting);
        Services.AddSingleton<IAbpAuthorizationService>(granting);
        Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private static IContactAppService ContactsService()
    {
        var contacts = Substitute.For<IContactAppService>();
        contacts.GetListAsync(Arg.Any<GetContactsInput>())
            .Returns(new PagedResultDto<ContactDto>(0, []));
        contacts.SendInvitationAsync(Arg.Any<Guid>()).Returns(Task.CompletedTask);
        contacts.ResendInvitationAsync(Arg.Any<Guid>()).Returns(Task.CompletedTask);
        contacts.GetAsync(Arg.Any<Guid>()).Returns(call => Sample());
        return contacts;
    }

    private static IContactInvitationSettingsAppService Settings(string channels)
    {
        var settings = Substitute.For<IContactInvitationSettingsAppService>();
        settings.GetAsync().Returns(new ContactInvitationSettingsDto
        {
            Channels = channels,
            Enabled = true,
            AcceptUrlTemplate = "https://crm.example/support/chat?invitation={InvitationToken}",
            PublicChatUrlTemplate = "https://crm.example/support/chat?invitation={InvitationToken}"
        });
        return settings;
    }

    private static IUiMessageService Messages(bool confirm, Action<string> capture)
    {
        var messages = Substitute.For<IUiMessageService>();
        messages.ConfirmAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(call =>
            {
                capture(call.ArgAt<string>(0));
                return confirm;
            });
        messages.SuccessAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        messages.ErrorAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<Action<UiMessageOptions>?>())
            .Returns(Task.CompletedTask);
        return messages;
    }

    private static ContactDto Sample() => new()
    {
        Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        DisplayName = "QA Stage",
        Email = Recipient
    };

    private static async Task Invoke(object instance, string name, params object[] args)
    {
        var method = instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.NotNull(method);
        var task = (Task)method!.Invoke(instance, args.Length == 0 ? null : args)!;
        await task;
    }

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity("test"));

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(AuthorizationResult.Success());
    }

    private sealed class ArgumentLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => ArgumentLocalizer.Instance;
        public IStringLocalizer Create(string baseName, string location) => ArgumentLocalizer.Instance;
    }

    private sealed class ArgumentLocalizer : IStringLocalizer
    {
        public static readonly ArgumentLocalizer Instance = new();
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] =>
            new(name, arguments.Length == 0 ? name : name + " " + string.Join(" ", arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class ArgumentLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);
        public LocalizedString this[string name, params object[] arguments] =>
            new(name, arguments.Length == 0 ? name : name + " " + string.Join(" ", arguments), resourceNotFound: false);
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
