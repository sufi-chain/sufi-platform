using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Application.Tests.Workspaces;

public class WorkspaceSoftDeleteUniqueTests : SufiAITestBase<SufiAIApplicationTestModule>
{
    [Fact]
    public async Task Soft_deleted_workspace_name_can_be_recreated()
    {
        var service = GetRequiredService<IWorkspaceAppService>();
        var name = "reuse-" + Guid.NewGuid().ToString("N");
        var created = await service.CreateAsync(new CreateWorkspaceDto
        {
            Name = name,
            Provider = AIProviderType.OpenAI,
            Model = "gpt-4o-mini",
            ApiKey = "sk-test-key",
            ApiBaseUrl = "https://api.openai.com/v1"
        });

        await service.DeleteAsync(created.Id);

        var recreated = await service.CreateAsync(new CreateWorkspaceDto
        {
            Name = name,
            Provider = AIProviderType.OpenAI,
            Model = "gpt-4o-mini",
            ApiKey = "sk-test-key",
            ApiBaseUrl = "https://api.openai.com/v1"
        });

        recreated.Name.ShouldBe(name);
        recreated.Id.ShouldNotBe(created.Id);
    }
}
