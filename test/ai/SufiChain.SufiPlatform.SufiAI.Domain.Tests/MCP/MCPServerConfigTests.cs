using System;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiAI.MCP.Entities;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Domain.Tests.MCP;

public class MCPServerConfigTests
{
    [Fact]
    public void Stdio_configuration_uses_the_localized_stdio_code()
    {
        var server = new MCPServer(Guid.NewGuid(), "http-server", "HTTP server", MCPTransportType.SSE);

        var error = Should.Throw<Volo.Abp.BusinessException>(() => server.ConfigureStdio("python3", null));

        error.Code.ShouldBe(AIErrorCodes.MCPStdioConfigInvalid);
    }

    [Fact]
    public void Http_configuration_uses_the_localized_http_code()
    {
        var server = new MCPServer(Guid.NewGuid(), "stdio-server", "STDIO server", MCPTransportType.STDIO);

        var error = Should.Throw<Volo.Abp.BusinessException>(() => server.ConfigureHttpEndpoint("https://mcp.example"));

        error.Code.ShouldBe(AIErrorCodes.MCPHttpConfigInvalid);
    }
}
