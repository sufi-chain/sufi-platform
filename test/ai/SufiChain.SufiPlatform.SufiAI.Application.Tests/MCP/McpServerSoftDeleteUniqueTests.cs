using Shouldly;
using SufiChain.SufiPlatform.SufiAI.MCP.Servers;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Application.Tests.MCP;

public class McpServerSoftDeleteUniqueTests : SufiAITestBase<McpEnvironmentAuditTestModule>
{
    [Fact]
    public async Task Soft_deleted_mcp_key_can_be_recreated()
    {
        var service = GetRequiredService<IMCPServerAppService>();
        var key = "reuse-" + Guid.NewGuid().ToString("N")[..12];
        var created = await service.CreateAsync(new CreateMCPServerDto
        {
            Key = key,
            Name = "Reuse " + key,
            TransportType = "STDIO",
            Command = "python3",
            BindingMode = "TenantLevel"
        });

        await service.DeleteAsync(created.Id);

        var recreated = await service.CreateAsync(new CreateMCPServerDto
        {
            Key = key,
            Name = "Reuse again " + key,
            TransportType = "STDIO",
            Command = "python3",
            BindingMode = "TenantLevel"
        });

        recreated.Key.ShouldBe(key);
        recreated.Id.ShouldNotBe(created.Id);
    }
}
