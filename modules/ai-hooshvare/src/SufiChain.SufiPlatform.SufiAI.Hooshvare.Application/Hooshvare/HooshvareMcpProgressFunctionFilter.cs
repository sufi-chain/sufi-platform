using System.Text.Json;
using Microsoft.SemanticKernel;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Reports MCP / kernel function start and completion as turn progress for the live chat UI.
/// </summary>
public sealed class HooshvareMcpProgressFunctionFilter : IFunctionInvocationFilter
{
    private readonly IHooshvareTurnProgressReporter _progressReporter;

    public HooshvareMcpProgressFunctionFilter(IHooshvareTurnProgressReporter progressReporter)
    {
        _progressReporter = progressReporter;
    }

    public async Task OnFunctionInvocationAsync(
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, Task> next)
    {
        var toolName = ResolveToolName(context.Function);

        await _progressReporter.ReportAsync(new HooshvareTurnProgressDto
        {
            Stage = HooshvareTurnProgressStages.CallingTool,
            Status = HooshvareTurnProgressStatuses.Started,
            ToolName = toolName
        });

        try
        {
            // KernelArguments implements IDictionary<string, object>, which is not
            // IDictionary<string, object?>. Copy, fill the desk project or calendar, then write back.
            var arguments = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var argument in context.Arguments)
            {
                arguments[argument.Key] = argument.Value;
            }

            ChatAgentDeskScope.Enforce(toolName, arguments);
            foreach (var argument in arguments)
            {
                context.Arguments.TryGetValue(argument.Key, out var current);
                if (argument.Value is not null && !Equals(current, argument.Value))
                {
                    context.Arguments[argument.Key] = argument.Value;
                }
            }

            await next(context);
            var failed = ToolReturnedFailure(context.Result);
            if (!failed)
            {
                HooshvareToolSession.NoteInvokedTool(toolName);
                HooshvareToolSession.NoteCmsWrite(
                    toolName,
                    context.Result?.ToString(),
                    ReadPageId(arguments));
            }

            await _progressReporter.ReportAsync(new HooshvareTurnProgressDto
            {
                Stage = HooshvareTurnProgressStages.ToolResult,
                Status = failed
                    ? HooshvareTurnProgressStatuses.Failed
                    : HooshvareTurnProgressStatuses.Succeeded,
                ToolName = toolName
            });
        }
        catch
        {
            await _progressReporter.ReportAsync(new HooshvareTurnProgressDto
            {
                Stage = HooshvareTurnProgressStages.ToolResult,
                Status = HooshvareTurnProgressStatuses.Failed,
                ToolName = toolName
            });
            throw;
        }
    }

    private static Guid? ReadPageId(IReadOnlyDictionary<string, object?> arguments)
    {
        foreach (var key in new[] { "pageId", "PageId" })
        {
            if (!arguments.TryGetValue(key, out var value) || value is null)
            {
                continue;
            }

            var parsed = AsGuid(value);
            if (parsed is Guid id && id != Guid.Empty)
            {
                return id;
            }
        }

        return null;
    }

    private static Guid? AsGuid(object value)
    {
        if (value is Guid guid)
        {
            return guid;
        }

        if (value is JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.String
                && Guid.TryParse(element.GetString(), out var fromString))
            {
                return fromString;
            }

            var raw = element.ToString();
            if (Guid.TryParse(raw.Trim().Trim('"'), out var fromJson))
            {
                return fromJson;
            }
        }

        var text = value.ToString()?.Trim().Trim('"');
        return Guid.TryParse(text, out var parsed) ? parsed : null;
    }

    private static bool ToolReturnedFailure(FunctionResult? result)
    {
        var text = result?.ToString() ?? string.Empty;
        return text.Contains("CMS:PageNotFound", StringComparison.Ordinal)
            || text.Contains("CMS:StyleGuardRejected", StringComparison.Ordinal)
            || text.Contains("CMS:PageSlugAlreadyExists", StringComparison.Ordinal)
            || text.Contains("CMS:PageDraftNotEmpty", StringComparison.Ordinal)
            || text.Contains("can not be null", StringComparison.OrdinalIgnoreCase)
            || text.Contains("(Parameter '", StringComparison.Ordinal)
            || text.Contains("Already this agent", StringComparison.Ordinal)
            || text.Contains("InvalidAgentToolScope", StringComparison.Ordinal)
            || text.Contains("InvalidAgentSchedule", StringComparison.Ordinal)
            || text.Contains("AgentSessionRequired", StringComparison.Ordinal)
            || text.Contains("AgentAlreadyActive", StringComparison.Ordinal)
            || text.Contains("AgentSkillNameRequired", StringComparison.Ordinal)
            || text.Contains("AgentScheduleIncomplete", StringComparison.Ordinal)
            || text.Contains("InvalidAgentRunSteps", StringComparison.Ordinal)
            || text.Contains("InvalidAgentApprovalRule", StringComparison.Ordinal)
            || text.Contains("InvalidAgentGovernanceBudget", StringComparison.Ordinal)
            || text.Contains("AgentProjectOutOfScope", StringComparison.Ordinal)
            || text.Contains("AgentCalendarOutOfScope", StringComparison.Ordinal)
            || text.Contains("DefaultCalendarCannotDetach", StringComparison.Ordinal)
            || text.Contains("AgentQuestionMissing", StringComparison.Ordinal)
            || text.Contains("AgentUserRequired", StringComparison.Ordinal);
    }

    private static string ResolveToolName(KernelFunction function)
    {
        // Kernel identifiers replace dots with underscores and cannot be reversed reliably.
        // Progress/localization must use the registry identity preserved by the registrar.
        if (function.Metadata.AdditionalProperties.TryGetValue(
                MCPKernelToolRegistrar.ToolNameMetadataKey, out var originalName) &&
            originalName is string toolName && !string.IsNullOrWhiteSpace(toolName))
        {
            return toolName;
        }

        var plugin = function.PluginName;
        var name = function.Name;
        if (string.IsNullOrWhiteSpace(plugin))
        {
            return name;
        }

        return $"{plugin}.{name}";
    }
}
