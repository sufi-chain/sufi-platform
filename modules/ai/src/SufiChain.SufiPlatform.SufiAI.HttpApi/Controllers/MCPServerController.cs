using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.MCP.Servers;
using SufiChain.SufiPlatform.SufiAI.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Controllers;

[Area(AIRemoteServiceConsts.ModuleName)]
[RemoteService(Name = AIRemoteServiceConsts.RemoteServiceName)]
[Route("api/ai/mcp/servers")]
[Authorize(AIPermissions.MCPServers.Default)]
public class MCPServerController : AIController, IMCPServerAppService
{
    private readonly IMCPServerAppService _mcpServerAppService;

    public MCPServerController(IMCPServerAppService mcpServerAppService)
    {
        _mcpServerAppService = mcpServerAppService;
    }

    [HttpGet]
    public virtual Task<List<MCPServerDto>> GetListAsync()
    {
        return _mcpServerAppService.GetListAsync();
    }

    [HttpGet("{id}")]
    public virtual Task<MCPServerDto> GetAsync(Guid id)
    {
        return _mcpServerAppService.GetAsync(id);
    }

    [HttpPost]
    [Authorize(AIPermissions.MCPServers.Create)]
    public virtual Task<MCPServerDto> CreateAsync(CreateMCPServerDto input)
    {
        return _mcpServerAppService.CreateAsync(input);
    }

    [HttpPut("{id}")]
    [Authorize(AIPermissions.MCPServers.Edit)]
    public virtual Task<MCPServerDto> UpdateAsync(Guid id, UpdateMCPServerDto input)
    {
        return _mcpServerAppService.UpdateAsync(id, input);
    }

    [HttpDelete("{id}")]
    [Authorize(AIPermissions.MCPServers.Delete)]
    public virtual Task DeleteAsync(Guid id)
    {
        return _mcpServerAppService.DeleteAsync(id);
    }

    [HttpPost("{id}/enable")]
    [Authorize(AIPermissions.MCPServers.Edit)]
    public virtual Task EnableAsync(Guid id)
    {
        return _mcpServerAppService.EnableAsync(id);
    }

    [HttpPost("{id}/disable")]
    [Authorize(AIPermissions.MCPServers.Edit)]
    public virtual Task DisableAsync(Guid id)
    {
        return _mcpServerAppService.DisableAsync(id);
    }

    [HttpPost("{id}/test-connection")]
    [Authorize(AIPermissions.MCPServers.Edit)]
    public virtual Task<McpConnectionTestResult> TestConnectionAsync(Guid id)
    {
        return _mcpServerAppService.TestConnectionAsync(id);
    }

    [HttpPost("{id}/refresh-tools")]
    [Authorize(AIPermissions.MCPServers.Edit)]
    public virtual Task<McpConnectionTestResult> RefreshServerToolsAsync(Guid id)
    {
        return _mcpServerAppService.RefreshServerToolsAsync(id);
    }
}
