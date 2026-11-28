using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Features;

public class FeatureReadBatchTests
{
    [Fact]
    public void FeaturesModal_Loading_SaveDisabled()
    {
        var modal = Read("features", "SufiChain.SufiPlatform.Features.Blazor", "Components", "FeaturesModal.razor");
        modal.ShouldContain("IsOperationLoading(LoadingKeys.LoadFeatures) || !_groups.Any()");
    }

    [Fact]
    public void FeaturesModal_EmptyTree_SaveDisabled()
    {
        var modal = Read("features", "SufiChain.SufiPlatform.Features.Blazor", "Components", "FeaturesModal.razor");
        modal.ShouldContain("!_groups.Any()");
        var roles = Read("identity", "SufiChain.SufiPlatform.Identity.Blazor", "Components", "PermissionsModal.razor");
        roles.ShouldContain("GetTotalPermissionCount() == 0");
    }

    [Fact]
    public void GetAsync_reads_each_provider_once()
    {
        var service = Read("features", "SufiChain.SufiPlatform.Features.Application", "FeatureAppService.cs");
        var get = service[service.IndexOf("GetAsync", StringComparison.Ordinal)..service.IndexOf("UpdateAsync", StringComparison.Ordinal)];
        get.ShouldContain("GetAllWithProviderAsync");
        get.ShouldNotContain("GetOrNullWithProviderAsync");
        var manager = Read("features", "SufiChain.SufiPlatform.Features.Domain", "FeatureManager.cs");
        manager.ShouldContain("stored.GetAllAsync");
    }

    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(new[] { dir.FullName, "modules", parts[0], "src" }.Concat(parts.Skip(1)).ToArray());
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
