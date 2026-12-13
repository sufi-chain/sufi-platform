using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Localization;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Models sometimes emit tool calls as plain-text markup. Parse reliable invoke blocks into
/// real MCP tool calls; otherwise strip the markup and return a localized notice so chat does not hang.
/// Applies to answer and routing-model text alike.
/// </summary>
public class HooshvareTextToolCallMarkupHandler : ITransientDependency
{
    private readonly IMCPToolExecutor _toolExecutor;
    private readonly ISufiAIChatService _chat;
    private readonly IStringLocalizer<AIResource> _localizer;
    private readonly ILogger<HooshvareTextToolCallMarkupHandler> _logger;

    public HooshvareTextToolCallMarkupHandler(
        IMCPToolExecutor toolExecutor,
        ISufiAIChatService chat,
        IStringLocalizer<AIResource> localizer,
        ILogger<HooshvareTextToolCallMarkupHandler> logger)
    {
        _toolExecutor = toolExecutor;
        _chat = chat;
        _localizer = localizer;
        _logger = logger;
    }

    public virtual async Task<SufiAIChatResponse> ApplyAsync(
        HooshvareOrchestrationResult orchestration,
        SufiAIChatResponse response,
        Guid? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        var processed = TextToolCallMarkup.Process(response.Content);
        if (!processed.HadMarkup)
        {
            return response;
        }

        if (processed.Calls.Count > 0)
        {
            var toolBlock = await ExecuteParsedCallsAsync(
                orchestration,
                processed.Calls,
                sessionId,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(toolBlock))
            {
                var followUp = await _chat.CompleteAsync(new SufiAIChatRequest
                {
                    WorkspaceName = orchestration.Request.WorkspaceName,
                    ModelConfigurationId = orchestration.Request.ModelConfigurationId,
                    SystemPrompt = orchestration.Request.SystemPrompt,
                    Temperature = orchestration.Request.Temperature,
                    Messages = orchestration.Request.Messages
                        .Append(new SufiAIChatMessage
                        {
                            Role = SufiAIChatRoles.Assistant,
                            Content = processed.CleanText
                        })
                        .Append(new SufiAIChatMessage
                        {
                            Role = SufiAIChatRoles.User,
                            Content =
                                "The previous assistant message tried to call tools as text markup. " +
                                "Tool results follow. Reply to the user with a clear answer; do not emit tool markup.\n\n" +
                                toolBlock
                        })
                        .ToList()
                }, cancellationToken);

                if (!string.IsNullOrWhiteSpace(followUp.Content) &&
                    !TextToolCallMarkup.ContainsMarkup(followUp.Content))
                {
                    return followUp;
                }

                var combined = string.IsNullOrWhiteSpace(processed.CleanText)
                    ? toolBlock
                    : processed.CleanText + "\n\n" + toolBlock;
                response.Content = combined;
                return response;
            }
        }

        var notice = _localizer[TextToolCallMarkup.NoticeLocalizationKey].Value;
        var cleaned = string.IsNullOrWhiteSpace(processed.CleanText)
            ? notice
            : processed.CleanText + "\n\n" + notice;
        response.Content = cleaned;
        return response;
    }

    private async Task<string> ExecuteParsedCallsAsync(
        HooshvareOrchestrationResult orchestration,
        IReadOnlyList<TextToolCallMarkup.ParsedCall> calls,
        Guid? sessionId,
        CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        var workspaceName = orchestration.WorkspaceBinding.WorkspaceName;
        var sessionKey = sessionId?.ToString("D");

        foreach (var call in calls)
        {
            var toolName = ResolveToolName(call.Name, orchestration.AllowedMcpToolNames);
            if (string.IsNullOrWhiteSpace(toolName))
            {
                _logger.LogWarning(
                    "Text tool-call markup named an unknown tool. ParsedName={ParsedName}",
                    call.Name);
                builder.AppendLine($"Tool `{call.Name}`: not available.");
                continue;
            }

            try
            {
                var parameters = call.Arguments.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value,
                    StringComparer.OrdinalIgnoreCase);
                var result = await _toolExecutor.ExecuteAsync(
                    workspaceName,
                    toolName,
                    parameters,
                    sessionKey,
                    cancellationToken);
                if (result.Success)
                {
                    builder.AppendLine($"Tool `{toolName}` result:");
                    builder.AppendLine(SerializeResult(result.Result));
                }
                else
                {
                    builder.AppendLine($"Tool `{toolName}` failed: {result.ErrorMessage}");
                }
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Text tool-call markup execution failed. ToolName={ToolName}",
                    toolName);
                builder.AppendLine($"Tool `{toolName}` failed: {exception.Message}");
            }
        }

        return builder.ToString().Trim();
    }

    private static string? ResolveToolName(string parsedName, IReadOnlyCollection<string> allowed)
    {
        if (allowed == null || allowed.Count == 0)
        {
            return parsedName;
        }

        var exact = allowed.FirstOrDefault(name =>
            string.Equals(name, parsedName, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
        {
            return exact;
        }

        var bySuffix = allowed.FirstOrDefault(name =>
            name.EndsWith("." + parsedName, StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("__" + parsedName, StringComparison.OrdinalIgnoreCase) ||
            name.Equals(parsedName, StringComparison.OrdinalIgnoreCase));
        return bySuffix;
    }

    private static string SerializeResult(object? result)
    {
        if (result == null)
        {
            return "(empty)";
        }

        if (result is string text)
        {
            return text;
        }

        try
        {
            return JsonSerializer.Serialize(result);
        }
        catch (Exception)
        {
            return result.ToString() ?? "(empty)";
        }
    }
}
