using System.Text.Json;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Data;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Playground.Tests;

public class IranMcpHooshvareSeedTests
{
    [Fact]
    public void Snapshots_include_six_public_groups_and_retire_legacy_rows()
    {
        var contributor = CreateContributor();

        var snapshots = contributor.GetSnapshots();
        var groups = snapshots.Where(snapshot => IranMcpJobHooshvareAccess.IsGroupKey(snapshot.Key)).ToList();
        var jobs = snapshots.Where(snapshot => IranMcpJobHooshvareAccess.IsJobKey(snapshot.Key)).ToList();
        var categories = snapshots.Where(snapshot =>
            !IranMcpJobHooshvareAccess.IsJobKey(snapshot.Key)
            && !IranMcpJobHooshvareAccess.IsGroupKey(snapshot.Key)).ToList();

        Assert.Equal(41, snapshots.Count);
        Assert.Equal(28, categories.Count);
        Assert.Equal(IranMcpJobHooshvareAccess.Keys.Count, jobs.Count);
        Assert.Equal(IranMcpJobHooshvareAccess.GroupKeys.Count, groups.Count);
        Assert.DoesNotContain(snapshots, snapshot => snapshot.Key is "IranMcp:Business" or "IranMcp:Messaging" or "IranMcp:Crypto");

        foreach (var snapshot in categories)
        {
            Assert.Null(snapshot.Definition.RequiredFeatureName);
            Assert.False(snapshot.Definition.DefaultEnabled);
            Assert.False(snapshot.Definition.IsPublic);
            Assert.False(snapshot.Definition.HasPublicSafetyPolicy);
            Assert.InRange(snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.Count, 1, 24);
        }

        foreach (var snapshot in jobs)
        {
            Assert.Equal(SufiAiHooshvaresFeatures.IranMcp, snapshot.Definition.RequiredFeatureName);
            Assert.False(snapshot.Definition.DefaultEnabled);
            Assert.False(snapshot.Definition.IsPublic);
            Assert.False(snapshot.Definition.HasPublicSafetyPolicy);
            Assert.Equal(24, snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.Count);
        }

        foreach (var snapshot in groups)
        {
            Assert.Equal(SufiAiHooshvaresFeatures.IranMcp, snapshot.Definition.RequiredFeatureName);
            Assert.True(snapshot.Definition.DefaultEnabled);
            Assert.True(snapshot.Definition.IsPublic);
            Assert.True(snapshot.Definition.HasPublicSafetyPolicy);
            Assert.True(snapshot.Definition.RuntimeOptions.UseMcpTools);
            Assert.InRange(
                snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.Count,
                1,
                IranMcpHooshvareDataSeedContributor.MaxAllowedToolsPerGroup);
            Assert.All(
                snapshot.Definition.RuntimeOptions.AllowedMcpToolNames,
                name => Assert.StartsWith("external.", name, StringComparison.Ordinal));
        }

        AssertReviewedReadTools(jobs.Concat(groups).ToList());
    }

    [Fact]
    public void Each_group_exposes_at_least_one_tool_for_fake_mcp_calls()
    {
        var contributor = CreateContributor();
        foreach (var key in IranMcpJobHooshvareAccess.GroupKeys)
        {
            var snapshot = Assert.Single(contributor.GetSnapshots(), item => item.Key == key);
            var tool = Assert.Single(snapshot.Definition.RuntimeOptions.AllowedMcpToolNames.Take(1));
            Assert.StartsWith("external.", tool, StringComparison.Ordinal);
            // Routing + answer path both resolve the same allowed tool list for the group.
            Assert.Contains(tool, snapshot.Definition.RuntimeOptions.AllowedMcpToolNames);
        }
    }

    [Fact]
    public void Re_reading_snapshots_does_not_duplicate_group_keys()
    {
        var contributor = CreateContributor();
        var first = contributor.GetSnapshots().Select(item => item.Key).ToList();
        var second = contributor.GetSnapshots().Select(item => item.Key).ToList();
        Assert.Equal(first.Count, first.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(first, second);
    }

    private static void AssertReviewedReadTools(IReadOnlyList<PlatformHooshvareSeedSnapshot> snapshots)
    {
        var catalogPath = FindCatalog();
        using var document = JsonDocument.Parse(File.ReadAllText(catalogPath));
        var effects = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var server in document.RootElement.GetProperty("servers").EnumerateArray())
        {
            var serverName = server.GetProperty("name").GetString();
            foreach (var tool in server.GetProperty("tools").EnumerateArray())
            {
                effects[$"external.{serverName}.{tool.GetProperty("name").GetString()}"] = tool.GetProperty("effect").GetString() ?? "";
            }
        }

        foreach (var snapshot in snapshots)
        {
            Assert.All(snapshot.Definition.RuntimeOptions.AllowedMcpToolNames, name =>
            {
                Assert.True(effects.TryGetValue(name, out var effect), name);
                Assert.Equal("read", effect);
            });
            var blob = string.Join('\n', snapshot.Texts!.DisplayName.Values.Concat(snapshot.Texts.SystemPrompt.Values));
            Assert.DoesNotContain("TOKEN", blob, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("secret", blob, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("password", blob, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string FindCatalog()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "deploy", "iran-mcp", "catalog", "catalog.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("catalog.json was not found from the test output directory.");
    }

    [Fact]
    public async Task Tenant_seed_does_not_publish_the_host_definitions()
    {
        var contributor = CreateContributor();
        await contributor.SeedAsync(new DataSeedContext(Guid.NewGuid()));
    }

    private static IranMcpHooshvareDataSeedContributor CreateContributor()
    {
        return new IranMcpHooshvareDataSeedContributor(
            null!,
            new HooshvareLocalizedShortcutPromptsBuilder(Options.Create(new AbpLocalizationOptions())),
            null!,
            null!);
    }
}
