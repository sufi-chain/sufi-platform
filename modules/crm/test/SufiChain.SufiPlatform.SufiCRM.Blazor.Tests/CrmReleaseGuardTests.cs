using System.Text.Json;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Blazor.Tests;

public class CrmReleaseGuardTests
{
    [Fact]
    public void Telegram_unique_indexes_filter_soft_deleted_contacts()
    {
        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.EntityFrameworkCore",
            "EntityFrameworkCore", "ContactsDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueWhere(builder, SufiIndexRule.IsNotNull(\"TelegramUserId\"), SufiIndexRule.ActiveRows)");

        foreach (var mongo in new[]
                 {
                     FindRepoFile("src", "SufiChain.SufiPlatform.SufiCRM.Contacts.MongoDB", "MongoDB", "ContactsMongoDbContext.cs"),
                     FindRepoFile("src", "SufiChain.SufiPlatform.SufiCRM.MongoDB", "MongoDB", "CrmMongoDbContext.cs")
                 })
        {
            var source = File.ReadAllText(mongo);
            source.ShouldContain("Filter.Type(\"TelegramUserId\", BsonType.String)");
            source.ShouldContain("Filter.Eq(\"IsDeleted\", false)");
        }
    }

    [Fact]
    public void Visitor_safe_bridge_omits_invitation_token()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Application",
            "Onboarding", "ContactOnboardingBridgeAppService.cs"));
        source.ShouldContain("includeInvitationToken: false");
        source.ShouldContain("InvitationToken = includeInvitationToken ? contact.InvitationToken ?? string.Empty : string.Empty");
    }

    [Fact]
    public void Contact_list_and_ui_use_active_invitation()
    {
        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Application",
            "Contacts", "ContactAppService.cs"))
            .ShouldContain("IsInvitationActive = contact.IsInvitationActive(Clock.Now)");
        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Domain.Shared",
            "SufiCRMContactsDomainSharedModule.cs"))
            .ShouldContain("MapCodeNamespace(\"SufiCRM\"");

        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Contacts.razor"))
            .ShouldContain("cellContext.Item.IsInvitationActive");

        var dialog = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Components", "ContactInvitationDialog.razor"));
        dialog.ShouldContain("_contact.IsInvitationActive");
        dialog.ShouldNotContain("InvitationToken != null");

        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Components", "ContactInvitationDialog.razor.cs"))
            .ShouldContain("ConfirmRevokeInvitation");
    }

    [Fact]
    public void Company_and_pipeline_delete_ask_for_confirmation()
    {
        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Blazor", "Pages", "Companies.razor.cs"))
            .ShouldContain("ConfirmDeleteCompany");
        File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Blazor", "Pages", "Pipelines.razor.cs"))
            .ShouldContain("ConfirmDeletePipeline");
    }

    [Fact]
    public void Import_dialog_uses_localized_drop_hint()
    {
        var source = File.ReadAllText(FindRepoFile(
            "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Blazor",
            "Pages", "Components", "ContactImportDialog.razor"));
        source.ShouldContain("ImportDropHint");
        source.ShouldContain("ImportAllowedCsv");
        source.ShouldNotContain("Drag and drop files here");
    }

    [Fact]
    public void Release_localization_keys_exist_in_four_cultures()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var contacts = ReadTexts(FindRepoFile(
                "src", "SufiChain.SufiPlatform.SufiCRM.Contacts.Domain.Shared",
                "Localization", "Contacts", culture + ".json"));
            contacts.ShouldContainKey("SufiCRM:MaxContactsReached");
            contacts.ShouldContainKey("ImportDropHint");
            contacts.ShouldContainKey("ImportAllowedCsv");
            contacts["SufiCRM:MaxContactsReached"].ShouldNotBeNullOrWhiteSpace();

            var crm = ReadTexts(FindRepoFile(
                "src", "SufiChain.SufiPlatform.SufiCRM.Domain.Shared",
                "Localization", "Crm", culture + ".json"));
            crm.ShouldContainKey("SufiChain.SufiPlatform.SufiCRM:DealFeatureDisabled");
            crm.ShouldContainKey("ConfirmDeleteCompany");
            crm.ShouldContainKey("ConfirmDeletePipeline");
            crm["ConfirmDeleteCompany"].ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        var root = FindRepoDirectory("modules", "crm");
        foreach (var file in Directory.GetFiles(root, "FodyWeavers.xml", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
                file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            File.ReadAllText(file).ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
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

            var nested = Path.Combine(new[] { dir.FullName, "modules", "crm" }.Concat(parts).ToArray());
            if (File.Exists(nested))
            {
                return nested;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }

    private static string FindRepoDirectory(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (Directory.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(string.Join('/', parts));
    }
}
