using System;
using System.Collections.Generic;

namespace SufiChain.SufiPlatform.SufiAI.MCP.Execution;

/// <summary>
/// The task a decisions model needs before it judges a tool call.
/// The turn copies these onto the workspace context metadata.
/// </summary>
public static class McpDecisionContext
{
    public const string UserTextKey = "SufiAI.Decision.UserText";

    public const string AgentProfileIdKey = "SufiAI.Decision.AgentProfileId";

    public const string ProjectIdKey = "SufiAI.Decision.ProjectId";

    public static void Apply(
        IDictionary<string, object?> metadata,
        string? userText,
        Guid? agentProfileId,
        Guid? projectId)
    {
        if (!string.IsNullOrWhiteSpace(userText))
        {
            var text = userText.Trim();
            metadata[UserTextKey] = text.Length <= 2000 ? text : text[..2000];
        }

        if (agentProfileId is Guid agent)
        {
            metadata[AgentProfileIdKey] = agent.ToString("D");
        }

        if (projectId is Guid project)
        {
            metadata[ProjectIdKey] = project.ToString("D");
        }
    }

    public static string? Read(IReadOnlyDictionary<string, object?>? metadata, string key)
    {
        if (metadata == null || !metadata.TryGetValue(key, out var value) || value == null)
        {
            return null;
        }

        var text = value.ToString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
