using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.BackgroundJobs;

public class JobsReleaseReviewTests
{
    [Fact]
    public void Jobs_solution_lists_the_current_project_names()
    {
        var slnx = File.ReadAllText(Find("SufiChain.SufiPlatform.BackgroundJobs.slnx", "modules/jobs"));
        slnx.ShouldContain("SufiChain.SufiPlatform.BackgroundJobs.Application.csproj");
        slnx.ShouldContain("SufiChain.SufiPlatform.BackgroundJobs.MongoDB.csproj");
        slnx.ShouldNotContain("SufiChain.SufiAbp.BackgroundJobs");
    }

    [Fact]
    public void Persistent_store_replaces_the_abp_background_job_store()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Domain/BackgroundJobStore.cs"))
            .ShouldContain("[Dependency(ReplaceServices = true)]");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Domain/BackgroundJobStore.cs"))
            .ShouldContain("typeof(Volo.Abp.BackgroundJobs.IBackgroundJobStore)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Domain/IBackgroundJobStore.cs"))
            .ShouldContain("Volo.Abp.BackgroundJobs.IBackgroundJobStore");
        FindOptional("SufiChain.SufiPlatform.BackgroundJobs.Domain/BackgroundJobInfo.cs")
            .ShouldBeNull();
    }

    [Fact]
    public void Host_only_permissions_and_retry_clear_completion()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Application.Contracts/Permissions/BackgroundJobsPermissionDefinitionProvider.cs"))
            .ShouldContain("MultiTenancySides.Host");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Application/BackgroundJobAppService.cs"))
            .ShouldContain("job.CompletionTime = null;");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Application/Mcp/JobsInvestigatorMcpAppService.cs"))
            .ShouldContain("SummarizeArgs");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Blazor/Pages/BackgroundJobsManagement.razor"))
            .ShouldContain("AriaLabel=\"@L[\"SearchByJobName\"]\"");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.Application/FodyWeavers.xml"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.BackgroundJobs.EntityFrameworkCore.Tests/FodyWeavers.xml",
                "test/jobs"))
            .ShouldContain("ContinueOnCapturedContext=\"false\"");
    }

    private static string Find(string relative, string root = "modules/jobs/src")
    {
        var path = FindOptional(relative, root);
        if (path != null)
        {
            return path;
        }

        throw new DirectoryNotFoundException(relative);
    }

    private static string? FindOptional(string relative, string root = "modules/jobs/src")
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, root, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }
}
