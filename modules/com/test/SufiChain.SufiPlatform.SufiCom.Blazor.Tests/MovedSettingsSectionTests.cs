using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Settings;
using SufiChain.SufiPlatform.SufiCom.Chat.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Components;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Settings;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class MovedSettingsSectionTests
{
    [Fact]
    public async Task Communications_section_stays_hidden_without_manage_permission()
    {
        var groups = await LoadAsync(
            new CommunicationsSettingsGroupContributor(),
            granted: [],
            features: [SufiComFeatures.Names.EmailChannel]);

        groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Communications_section_stays_hidden_when_no_channel_feature_is_on()
    {
        var groups = await LoadAsync(
            new CommunicationsSettingsGroupContributor(),
            granted: [SufiComPermissions.Admin.Configuration.Manage],
            features: []);

        groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Communications_section_uses_one_group_for_the_provider_tabs()
    {
        var groups = await LoadAsync(
            new CommunicationsSettingsGroupContributor(),
            granted: [SufiComPermissions.Admin.Configuration.Manage],
            features: [SufiComFeatures.Names.Sms]);

        var group = groups.ShouldHaveSingleItem();
        group.Id.ShouldBe(CommunicationsSettingsSection.Id);
        group.Icon.ShouldBe("message-square");
        group.Order.ShouldBe(120);
        group.Policy.ShouldBe(SufiComPermissions.Admin.Configuration.Manage);
        group.ComponentType.ShouldBe(typeof(CommunicationsSettingsGroup));
        group.DisplayName.ShouldBe("SettingsSection:Communications");
        group.Description.ShouldBe("SettingsSection:Communications:Description");
    }

    [Fact]
    public async Task Communications_section_includes_retention_for_the_settings_permission_alone()
    {
        var groups = await LoadAsync(
            new CommunicationsSettingsGroupContributor(),
            granted: [SufiComPermissions.Admin.Settings.Manage],
            features: []);

        groups.ShouldHaveSingleItem().Id.ShouldBe(CommunicationsSettingsSection.Id);
    }

    [Fact]
    public async Task Retired_com_contributor_adds_no_second_communications_section()
    {
        var groups = await LoadAsync(
            new SufiComSettingsGroupContributor(),
            granted: [SufiComPermissions.Admin.Settings.Manage],
            features: []);

        groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Chat_section_requires_the_existing_settings_permission()
    {
        var hidden = await LoadAsync(new ChatSettingsGroupContributor(), granted: [], features: []);
        hidden.ShouldBeEmpty();

        var groups = await LoadAsync(
            new ChatSettingsGroupContributor(),
            granted: [ChatPermissions.Settings.Manage],
            features: [ChatFeatures.Enable]);

        var group = groups.ShouldHaveSingleItem();
        group.Id.ShouldBe(ChatSettingsSection.Id);
        group.Icon.ShouldBe("chat");
        group.Order.ShouldBe(130);
        group.Policy.ShouldBe(ChatPermissions.Settings.Manage);
        group.ComponentType.ShouldBe(typeof(ChatSettingsPage));
        group.DisplayName.ShouldBe("SettingsSection:Chat");
    }

    [Fact]
    public async Task Chat_section_stays_hidden_when_the_chat_feature_is_off()
    {
        var groups = await LoadAsync(
            new ChatSettingsGroupContributor(),
            granted: [ChatPermissions.Settings.Manage],
            features: []);

        groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Contact_invitation_section_reuses_the_send_invitation_permission()
    {
        var hidden = await LoadAsync(new ContactInvitationSettingsGroupContributor(), granted: [], features: []);
        hidden.ShouldBeEmpty();

        var groups = await LoadAsync(
            new ContactInvitationSettingsGroupContributor(),
            granted: [ContactsPermissions.Contacts.SendInvitation],
            features: []);

        var group = groups.ShouldHaveSingleItem();
        group.Id.ShouldBe(ContactInvitationSettingsSection.Id);
        group.Icon.ShouldBe("user-plus");
        group.Order.ShouldBe(150);
        group.Policy.ShouldBe(ContactsPermissions.Contacts.SendInvitation);
        group.ComponentType.ShouldBe(typeof(ContactInvitationSettingsDialog));
        group.DisplayName.ShouldBe("InvitationSettings");
        group.Description.ShouldBe("SettingsSection:Invitation:Description");
    }

    [Fact]
    public void Communications_labels_exist_in_persian_english_arabic_and_spanish()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var texts = ReadTexts(FindRepoFile(
                "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared",
                "Localization", "SufiCom", culture + ".json"));
            texts.ShouldContainKey("SettingsSection:Communications");
            texts.ShouldContainKey("SettingsSection:Communications:Description");
            texts.ShouldContainKey("SettingsSection:Communications:Empty");
        }

        ReadTexts(FindRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared",
            "Localization", "SufiCom", "en.json"))["SettingsSection:Communications"].ShouldBe("Communications");
        ReadTexts(FindRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Domain.Shared",
            "Localization", "SufiCom", "fa.json"))["SettingsSection:Communications"].ShouldBe("ارتباطات");
    }

    [Fact]
    public void Chat_and_invitation_labels_exist_in_four_cultures()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var chat = ReadTexts(FindRepoFile(
                "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Domain.Shared",
                "Localization", "Chat", culture + ".json"));
            chat.ShouldContainKey("SettingsSection:Chat");
            chat.ShouldContainKey("SettingsSection:Chat:Description");

            var contacts = ReadTexts(FindRepoFile(
                "modules", "crm", "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Domain.Shared",
                "Localization", "Contacts", culture + ".json"));
            contacts.ShouldContainKey("InvitationSettings");
            contacts.ShouldContainKey("SettingsSection:Invitation:Description");
        }

        var chatFa = ReadTexts(FindRepoFile(
            "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Domain.Shared",
            "Localization", "Chat", "fa.json"));
        chatFa["SettingsSection:Chat"].ShouldBe("گفت\u200cوگو");
        chatFa["SettingsTab:Assistants:InfoBanner"].ShouldContain("گفت\u200cوگو");
        chatFa["SettingsTab:Assistants:InfoBanner"].ShouldNotContain("پرامپت");
        chatFa["SettingsTab:Assistants:InfoBanner"].ShouldNotContain("گفتگو");
    }

    [Fact]
    public void Old_provider_and_chat_routes_redirect_into_the_settings_shell()
    {
        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "EmailChannelConfiguration.razor").ShouldNotContain("@page");
        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "EmailProviderSettingsRedirect.razor")
            .ShouldContain("@page \"/panel/admin/communications/providers/email-config\"");

        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "SmsProviderConfiguration.razor").ShouldNotContain("@page");
        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "SmsProviderSettingsRedirect.razor")
            .ShouldContain("@page \"/panel/admin/communications/providers/sms-config\"");

        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "VoiceProviderConfiguration.razor").ShouldNotContain("@page");
        ReadRepoFile(
            "modules", "com", "src", "SufiChain.SufiPlatform.SufiCom.Blazor",
            "Pages", "Admin", "VoiceProviderSettingsRedirect.razor")
            .ShouldContain("@page \"/panel/admin/communications/providers/voice-config\"");

        ReadRepoFile(
            "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor",
            "Pages", "Admin", "ChatSettingsPage.razor").ShouldNotContain("@page");
        ReadRepoFile(
            "modules", "com", "chat", "src", "SufiChain.SufiPlatform.SufiCom.Chat.Blazor",
            "Pages", "Admin", "ChatSettingsRedirect.razor")
            .ShouldContain("@page \"/panel/admin/communications/chat/settings\"");

        ReadRepoFile(
            "modules", "crm", "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Contacts.razor").ShouldContain("OpenInvitationSettingsAsync");
        ReadRepoFile(
            "modules", "crm", "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Contacts.razor").ShouldNotContain("ContactInvitationSettingsDialog");
    }

    private static async Task<IReadOnlyList<SettingComponentGroup>> LoadAsync(
        ISettingComponentContributor contributor,
        string[] granted,
        string[] features)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAuthorizationService>(new GrantList(granted));
        services.AddSingleton<IStringLocalizer<SufiComResource>, KeyLocalizer<SufiComResource>>();
        services.AddSingleton<IStringLocalizer<ChatResource>, KeyLocalizer<ChatResource>>();
        services.AddSingleton<IStringLocalizer<ContactsResource>, KeyLocalizer<ContactsResource>>();
        services.AddSingleton<IFeatureChecker>(new FeatureSet(features));
        return await SettingsGroupCatalog.LoadAsync([contributor], services.BuildServiceProvider());
    }

    private static Dictionary<string, string> ReadTexts(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (!property.Name.Equals("texts", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in property.Value.EnumerateObject())
            {
                texts[item.Name] = item.Value.GetString() ?? string.Empty;
            }

            return texts;
        }

        throw new InvalidOperationException("No texts object in " + path);
    }

    private static string ReadRepoFile(params string[] parts) => File.ReadAllText(FindRepoFile(parts));

    private static string FindRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }

    private sealed class GrantList : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantList(IEnumerable<string> granted)
        {
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);
        }

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements)
        {
            return Task.FromResult(AuthorizationResult.Success());
        }

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName)
        {
            return Task.FromResult(_granted.Contains(policyName)
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
        }
    }

    private sealed class FeatureSet : IFeatureChecker
    {
        private readonly HashSet<string> _enabled;

        public FeatureSet(IEnumerable<string> enabled)
        {
            _enabled = new HashSet<string>(enabled, StringComparer.Ordinal);
        }

        public Task<string> GetOrNullAsync(string name)
        {
            return Task.FromResult(_enabled.Contains(name) ? "true" : "false");
        }

        public Task<bool> IsEnabledAsync(string name)
        {
            return Task.FromResult(_enabled.Contains(name));
        }
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
