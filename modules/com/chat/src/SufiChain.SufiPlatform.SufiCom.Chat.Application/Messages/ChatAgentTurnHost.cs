using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Messages;

/// <summary>
/// Chat-agent turns run on one host. The panel host shares the distributed bus, and a second
/// consumer resolves a different workspace and broadcasts <c>Chat:AiReplyFailed</c>.
/// </summary>
public static class ChatAgentTurnHost
{
    public const string SectionName = "ChatAgentTurns";

    public const string PanelHostApplicationName = "SufiChain.SufiPlatform.PanelHost";

    public static bool HandlesTurns(IServiceProvider services)
    {
        var configuration = services.GetService<IConfiguration>();
        var applicationName = services.GetService<IHostEnvironment>()?.ApplicationName;
        return HandlesTurns(configuration, applicationName, Assembly.GetEntryAssembly()?.GetName().Name);
    }

    public static bool HandlesTurns(IConfiguration? configuration, string? applicationName, string? entryAssemblyName)
    {
        var configured = configuration?.GetSection(SectionName)["Enabled"];
        if (bool.TryParse(configured, out var enabled))
        {
            return enabled;
        }

        return !IsPanelHost(applicationName) && !IsPanelHost(entryAssemblyName);
    }

    public static bool IsPanelHost(string? name)
    {
        return string.Equals(name, PanelHostApplicationName, StringComparison.OrdinalIgnoreCase);
    }
}
