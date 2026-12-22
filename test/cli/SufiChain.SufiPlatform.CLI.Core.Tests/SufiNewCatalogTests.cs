using System.Globalization;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Args;
using SufiChain.SufiPlatform.CLI.Commands;
using SufiChain.SufiPlatform.CLI.Modules;
using SufiChain.SufiPlatform.CLI.ProjectBuilding;
using SufiChain.SufiPlatform.CLI.ProjectBuilding.Steps;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class SufiNewCatalogTests
{
    private static readonly string[] PublishedModuleKeys =
    [
        "ai-hooshvare",
        "branding",
        "cms",
        "crm",
        "dashboard",
        "finance",
        "forms",
        "helpdesk",
        "com"
    ];

    [Fact]
    public void ModuleCatalog_lists_every_published_module()
    {
        var keys = ModuleCatalog.CreateAll().Select(module => module.Key).OrderBy(key => key).ToArray();

        keys.ShouldBe(PublishedModuleKeys.OrderBy(key => key).ToArray());
    }

    [Fact]
    public void New_pipeline_does_not_prompt_for_login_or_call_saas()
    {
        var root = FindRepoRoot();
        var cliRoot = Path.Combine(root, "framework");
        var sources = Directory.GetFiles(cliRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => path.Contains($"{Path.DirectorySeparatorChar}SufiChain.SufiPlatform.CLI", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .ToArray();
        var combined = string.Join('\n', sources);

        combined.ShouldNotContain("sufi login");
        combined.ShouldNotContain("SufiPlatform_CLI");
        combined.ShouldNotContain("/api/saas/");
        combined.ShouldNotContain("Sufi" + "Licensing");
        combined.ShouldNotContain("ce-license.json");
        combined.ShouldNotContain("RequestLicenseStep");
        combined.ShouldNotContain("--license");
        combined.ShouldNotContain("CliLoginRequiredException");

        var pipeline = new TemplateProjectBuilder().CreatePipeline(SampleArgs(), templatePath: null);
        pipeline.Steps.Select(step => step.GetType().Name).ShouldNotContain("RequestLicenseStep");
        string.Join('\n', pipeline.Steps.Select(step => step.Description))
            .ShouldNotContain("licen", Case.Insensitive);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Help_text_does_not_ask_for_login_or_a_licence(string culture)
    {
        var text = CliHelpText.For(CultureInfo.GetCultureInfo(culture));

        text.ShouldNotContain("sufi login");
        text.ShouldNotContain("--license");
        text.ShouldNotContain("SufiPlatform_CLI");
        text.ShouldNotContain("saas");
        text.ShouldContain("ModuleCatalog");
        text.ShouldContain("ai-hooshvare");
        text.ShouldContain("com");
        text.ShouldContain("finance");
        text.ShouldContain("--no-interactive");
    }

    [Fact]
    public void Cli_source_does_not_register_up_or_hardcode_the_spectre_version()
    {
        var root = FindRepoRoot();
        var program = File.ReadAllText(Path.Combine(root, "framework", "SufiChain.SufiPlatform.CLI", "Program.cs"));
        program.ShouldNotContain("UpCommand");
        program.ShouldNotContain("0.0.1-alpha");
        program.ShouldContain("AssemblyInformationalVersionAttribute");
        File.Exists(Path.Combine(root, "framework", "SufiChain.SufiPlatform.CLI", "Commands", "UpCommand.cs"))
            .ShouldBeFalse();
    }

    [Theory]
    [InlineData("SQL Server (recommended)", "sqlserver")]
    [InlineData("PostgreSQL", "postgresql")]
    [InlineData("MySQL", "mysql")]
    [InlineData("MariaDB", "mariadb")]
    [InlineData("SQLite", "sqlite")]
    public void Wizard_ef_provider_choice_maps_to_the_cli_key(string choice, string expected)
    {
        NewCommand.ParseWizardEfProvider(choice).ShouldBe(expected);
    }

    [Fact]
    public async Task Generated_host_references_SufiTheme_by_the_platform_version()
    {
        var root = FindRepoRoot();
        var webApp = await GeneratedCsprojAsync(root, "MyCompanyName.MyProjectName.Blazor.WebApp");
        var webAppClient = await GeneratedCsprojAsync(root, "MyCompanyName.MyProjectName.Blazor.WebApp.Client");

        webApp.ShouldContain("SufiChain.SufiTheme.Blazor.Server");
        webApp.ShouldContain("Version=\"$(SufiVersion)\"");
        webAppClient.ShouldContain("SufiChain.SufiTheme.Blazor.WebAssembly");
        webAppClient.ShouldContain("Version=\"$(SufiVersion)\"");

        foreach (var generated in new[] { webApp, webAppClient })
        {
            generated.ShouldNotContain("independent-projects");
            generated.ShouldNotContain("SufiTheme" + "Version");
        }
    }

    private static async Task<string> GeneratedCsprojAsync(string root, string project)
    {
        var path = Path.Combine(
            root,
            "templates",
            "app",
            "aspnet-core",
            "src",
            project,
            project + ".csproj");
        var context = new ProjectBuildContext { Args = SampleArgs() };
        context.Files[project + ".csproj"] = Encoding.UTF8.GetBytes(File.ReadAllText(path));
        await new TemplateMarkerProcessorStep().ExecuteAsync(context);
        return Encoding.UTF8.GetString(context.Files[project + ".csproj"]);
    }

    private static ProjectBuildArgs SampleArgs() => new()
    {
        SolutionName = "Acme.Demo",
        CompanyName = "Acme",
        ProjectName = "Demo",
        DatabaseProvider = DatabaseProvider.MongoDB,
        SolutionKind = SolutionKind.WebApp,
        IsTiered = false,
        OutputDirectory = Path.Combine(Path.GetTempPath(), "sufi-new-oss")
    };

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
