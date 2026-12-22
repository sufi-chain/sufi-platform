using System.IO.Compression;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.CLI.Args;
using SufiChain.SufiPlatform.CLI.ProjectBuilding;
using SufiChain.SufiPlatform.CLI.ProjectBuilding.Steps;
using SufiChain.SufiPlatform.CLI.Templates;
using Xunit;

namespace SufiChain.SufiPlatform.CLI.Tests;

public class CliTemplateSafetyTests
{
    [Fact]
    public void ExtractTemplateZip_keeps_forward_slash_paths_and_skips_build_output()
    {
        var zipPath = CreateZip(
            ("src/App/App.csproj", "<Project />"),
            ("src/App/bin/Debug/App.dll", "binary"),
            ("etc/docker/docker-compose.mongodb.yml.template", "services: {}"));

        try
        {
            var files = new TemplateManager().ExtractTemplateZip(zipPath);

            files.Keys.ShouldContain("src/App/App.csproj");
            files.Keys.ShouldContain("etc/docker/docker-compose.mongodb.yml.template");
            files.Keys.ShouldNotContain(key => key.Contains('\\'));
            files.Keys.ShouldNotContain(key => key.Contains("/bin/", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            File.Delete(zipPath);
        }
    }

    [Fact]
    public void ExtractTemplateZip_rejects_parent_directory_entries()
    {
        var zipPath = CreateZip(("../escape.txt", "nope"), ("ok.txt", "yes"));

        try
        {
            var error = Should.Throw<InvalidOperationException>(
                () => new TemplateManager().ExtractTemplateZip(zipPath));
            error.Message.ShouldContain("unsafe path");
        }
        finally
        {
            File.Delete(zipPath);
        }
    }

    [Fact]
    public async Task Non_interactive_generation_skips_migration_and_migrator_prompts()
    {
        var context = new ProjectBuildContext
        {
            Args = new ProjectBuildArgs
            {
                SolutionName = "Acme.Demo",
                CompanyName = "Acme",
                ProjectName = "Demo",
                DatabaseProvider = DatabaseProvider.EntityFrameworkCore,
                SolutionKind = SolutionKind.WebApp,
                IsTiered = false,
                OutputDirectory = Path.Combine(Path.GetTempPath(), "sufi-cli-skip-prompts"),
                SkipInteractivePrompts = true
            }
        };
        context.Symbols.Add("db:efcore");
        context.Files["src/Acme.Demo.EntityFrameworkCore/Acme.Demo.EntityFrameworkCore.csproj"] =
            Encoding.UTF8.GetBytes("<Project />");
        context.Files["src/Acme.Demo.DbMigrator/Acme.Demo.DbMigrator.csproj"] =
            Encoding.UTF8.GetBytes("<Project />");

        await new GenerateInitialMigrationStep().ExecuteAsync(context);
        await new RunDbMigratorStep().ExecuteAsync(context);
    }

    [Fact]
    public async Task CreateOutputStep_rejects_paths_that_escape_the_output_directory()
    {
        var outputDir = Path.Combine(Path.GetTempPath(), "sufi-cli-output-" + Guid.NewGuid().ToString("N"));
        var context = new ProjectBuildContext
        {
            Args = new ProjectBuildArgs
            {
                SolutionName = "Acme.Demo",
                CompanyName = "Acme",
                ProjectName = "Demo",
                DatabaseProvider = DatabaseProvider.MongoDB,
                SolutionKind = SolutionKind.WebApp,
                IsTiered = false,
                OutputDirectory = outputDir
            }
        };
        context.Files["../escape.txt"] = Encoding.UTF8.GetBytes("nope");

        try
        {
            var error = await Should.ThrowAsync<InvalidOperationException>(
                () => new CreateOutputStep().ExecuteAsync(context));
            error.Message.ShouldContain("unsafe output path");
        }
        finally
        {
            if (Directory.Exists(outputDir))
            {
                Directory.Delete(outputDir, recursive: true);
            }
        }
    }

    private static string CreateZip(params (string Path, string Content)[] entries)
    {
        var zipPath = Path.Combine(Path.GetTempPath(), "sufi-cli-zip-" + Guid.NewGuid().ToString("N") + ".zip");
        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var (path, content) in entries)
        {
            var entry = archive.CreateEntry(path);
            using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            writer.Write(content);
        }

        return zipPath;
    }
}
