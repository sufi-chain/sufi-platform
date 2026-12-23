using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Args;
using SufiChain.SufiPlatform.CLI.ProjectBuilding;
using SufiChain.SufiPlatform.CLI.ProjectBuilding.Steps;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class TemplateReleaseReviewTests
{
    [Fact]
    public void Template_fody_weavers_disable_captured_context()
    {
        var root = FindRepoRoot();
        var weavers = Directory.GetFiles(
            Path.Combine(root, "templates", "app"),
            "FodyWeavers.xml",
            SearchOption.AllDirectories);

        weavers.Length.ShouldBeGreaterThan(0);
        foreach (var path in weavers)
        {
            File.ReadAllText(path).ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Template_versions_include_required_platform_pins()
    {
        var versions = File.ReadAllText(Path.Combine(FindRepoRoot(), "templates", "app", "aspnet-core", "versions.props"));

        versions.ShouldContain("<MicrosoftExtensionsOptionsVersion>");
        versions.ShouldContain("<AngleSharpVersion>");
        versions.ShouldContain("<NpgsqlVersion>");
        versions.ShouldContain("<ScribanVersion>");
    }

    [Fact]
    public void Template_in_repo_project_references_use_the_platform_layout()
    {
        var root = Path.Combine(FindRepoRoot(), "templates", "app");
        var projects = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories);

        foreach (var path in projects)
        {
            var content = File.ReadAllText(path);
            content.ShouldNotContain(@"src\framework\");
            content.ShouldNotContain("src/framework/");
        }
    }

    [Fact]
    public void Template_does_not_publish_the_seeded_admin_password()
    {
        var localization = Path.Combine(
            FindRepoRoot(),
            "templates",
            "app",
            "aspnet-core",
            "src",
            "MyCompanyName.MyProjectName.Domain.Shared",
            "Localization",
            "DemoApp");

        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            var json = File.ReadAllText(Path.Combine(localization, culture + ".json"));
            json.ShouldNotContain("1q2w3E*");
            json.ShouldContain("\"Login\"");
            json.ShouldNotContain("abp.io");
        }
    }

    [Fact]
    public void Auth_server_account_controller_inherits_the_sufi_account_controller()
    {
        var source = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "templates",
            "app",
            "aspnet-core",
            "src",
            "MyCompanyName.MyProjectName.AuthServer",
            "Controllers",
            "AccountController.cs"));

        source.ShouldContain("class AccountController : SufiAccountController");
        source.ShouldNotContain("class AccountController : AccountController");
    }

    [Fact]
    public void Dockerfile_is_treated_as_a_text_template_file()
    {
        FileEntry.IsTextFile("src/Acme.Demo.Blazor.WebApp/Dockerfile").ShouldBeTrue();
    }

    [Fact]
    public void Generated_dockerfiles_build_from_the_solution_root()
    {
        var root = Path.Combine(FindRepoRoot(), "templates", "app", "aspnet-core", "src");
        foreach (var dockerfile in Directory.GetFiles(root, "Dockerfile", SearchOption.AllDirectories))
        {
            var content = File.ReadAllText(dockerfile);
            content.ShouldNotContain("hosts/single");
            content.ShouldNotContain("hosts/layered");
            content.ShouldContain("COPY src/ src/");
        }
    }

    [Fact]
    public async Task Mongo_generation_keeps_the_db_migrator_module()
    {
        var generated = await ProcessTemplateFileAsync(
            "MyCompanyName.MyProjectName.DbMigrator",
            "DemoAppDbMigratorModule.cs",
            DatabaseProvider.MongoDB);

        generated.ShouldContain("class DemoAppDbMigratorModule");
        generated.ShouldContain("DemoAppMongoDbModule");
        generated.ShouldNotContain("DemoAppEntityFrameworkCoreModule");
    }

    [Fact]
    public async Task Ef_generation_keeps_the_db_migrator_module()
    {
        var generated = await ProcessTemplateFileAsync(
            "MyCompanyName.MyProjectName.DbMigrator",
            "DemoAppDbMigratorModule.cs",
            DatabaseProvider.EntityFrameworkCore);

        generated.ShouldContain("class DemoAppDbMigratorModule");
        generated.ShouldContain("DemoAppEntityFrameworkCoreModule");
        generated.ShouldNotContain("DemoAppMongoDbModule");
    }

    [Fact]
    public async Task Mongo_http_api_host_uses_mongo_persistence_modules()
    {
        var generated = await ProcessTemplateFileAsync(
            "MyCompanyName.MyProjectName.HttpApi.Host",
            "DemoAppHttpApiHostModule.cs",
            DatabaseProvider.MongoDB,
            SolutionKind.Layered);

        generated.ShouldContain("DemoAppMongoDbModule");
        generated.ShouldContain("SufiFeaturesMongoDbModule");
        generated.ShouldNotContain("DemoAppEntityFrameworkCoreModule");
        generated.ShouldNotContain("SufiFeaturesEntityFrameworkCoreModule");
    }

    [Fact]
    public async Task WebApp_generation_adds_openiddict_packages_once()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "templates",
            "app",
            "aspnet-core",
            "src",
            "MyCompanyName.MyProjectName.Blazor.WebApp",
            "MyCompanyName.MyProjectName.Blazor.WebApp.csproj");
        var context = CreateContext(DatabaseProvider.MongoDB, SolutionKind.WebApp);
        var relative = "src/Acme.Demo.Blazor.WebApp/Acme.Demo.Blazor.WebApp.csproj";
        context.Files[relative] = Encoding.UTF8.GetBytes(File.ReadAllText(path));

        await new TemplateMarkerProcessorStep().ExecuteAsync(context);
        await new ConfigureSingleStep().ExecuteAsync(context);

        var generated = Encoding.UTF8.GetString(context.Files[relative]);
        CountOccurrences(generated, "SufiChain.SufiPlatform.OpenIddict.AspNetCore").ShouldBe(1);
        CountOccurrences(generated, "SufiChain.SufiPlatform.Identity.AspNetCore").ShouldBe(1);
    }

    [Fact]
    public async Task Generated_branding_replaces_shared_template_secrets()
    {
        var root = FindRepoRoot();
        var context = CreateContext(DatabaseProvider.EntityFrameworkCore, SolutionKind.WebApp);
        var webAppSettings = Path.Combine(
            root,
            "templates",
            "app",
            "aspnet-core",
            "src",
            "MyCompanyName.MyProjectName.Blazor.WebApp",
            "appsettings.json");
        context.Files["src/Acme.Demo.Blazor.WebApp/appsettings.json"] =
            Encoding.UTF8.GetBytes(File.ReadAllText(webAppSettings));

        await new ApplyBrandingStep().ExecuteAsync(context);

        var generated = Encoding.UTF8.GetString(context.Files["src/Acme.Demo.Blazor.WebApp/appsettings.json"]);
        generated.ShouldNotContain("Pqza5GUW966u9FbF");
        generated.ShouldNotContain("1q2w3e*");
        generated.ShouldContain("DefaultPassPhrase");
        generated.ShouldContain("ClientSecret");
    }

    private static async Task<string> ProcessTemplateFileAsync(
        string project,
        string fileName,
        DatabaseProvider databaseProvider,
        SolutionKind solutionKind = SolutionKind.WebApp)
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "templates",
            "app",
            "aspnet-core",
            "src",
            project,
            fileName);
        var context = CreateContext(databaseProvider, solutionKind);
        context.Files[fileName] = Encoding.UTF8.GetBytes(File.ReadAllText(path));
        await new TemplateMarkerProcessorStep().ExecuteAsync(context);
        return Encoding.UTF8.GetString(context.Files[fileName]);
    }

    private static ProjectBuildContext CreateContext(DatabaseProvider databaseProvider, SolutionKind solutionKind)
    {
        var args = new ProjectBuildArgs
        {
            SolutionName = "Acme.Demo",
            CompanyName = "Acme",
            ProjectName = "Demo",
            DatabaseProvider = databaseProvider,
            SolutionKind = solutionKind,
            IsTiered = false,
            OutputDirectory = Path.Combine(Path.GetTempPath(), "sufi-template-review")
        };
        var context = new ProjectBuildContext { Args = args };
        context.InitializeSymbols();
        return context;
    }

    private static int CountOccurrences(string content, string value)
    {
        var count = 0;
        for (var index = 0; (index = content.IndexOf(value, index, StringComparison.Ordinal)) >= 0; index += value.Length)
        {
            count++;
        }

        return count;
    }

    private static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SufiChain.SufiPlatform.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
