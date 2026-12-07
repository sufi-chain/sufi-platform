using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiAI.MCP.Audit;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.SufiAI.MCP.Execution;

public class MCPKernelToolRegistrar : IMCPKernelToolRegistrar, ITransientDependency
{
    /// <summary>Original registry name, before conversion to Semantic Kernel identifiers.</summary>
    public const string ToolNameMetadataKey = "SufiAI.MCP.ToolName";

    /// <summary>Resolved <see cref="AgentActionEffect"/> stored on the kernel function (sufi-chain#312).</summary>
    public const string EffectMetadataKey = "SufiAI.MCP.Effect";

    private readonly IMCPToolRegistry _toolRegistry;
    private readonly IEnumerable<IMcpToolDecisionGate> _gates;
    private readonly ILogger<MCPKernelToolRegistrar> _logger;
    private readonly ICurrentTenant? _currentTenant;
    private readonly ICurrentPrincipalAccessor? _principalAccessor;
    private readonly IServiceProvider? _serviceProvider;
    private readonly IMcpToolCallAuditor? _auditor;

    public MCPKernelToolRegistrar(
        IMCPToolRegistry toolRegistry,
        IEnumerable<IMcpToolDecisionGate> gates,
        ILogger<MCPKernelToolRegistrar> logger,
        ICurrentTenant? currentTenant = null,
        ICurrentPrincipalAccessor? principalAccessor = null,
        IServiceProvider? serviceProvider = null,
        IMcpToolCallAuditor? auditor = null)
    {
        _serviceProvider = serviceProvider;
        _currentTenant = currentTenant;
        _principalAccessor = principalAccessor;
        _toolRegistry = toolRegistry;
        _gates = gates;
        _logger = logger;
        _auditor = auditor;
    }

    public virtual async Task RegisterToolsAsync(
        Kernel kernel,
        WorkspaceContext context,
        IReadOnlyList<string> allowedToolNames,
        CancellationToken cancellationToken = default)
    {
        if (allowedToolNames.Count == 0)
        {
            return;
        }

        // sufi-chain#384: bind the turn's identity once, at registration (the turn entry point),
        // so every tool call in this kernel runs for this user even if the ambient principal changes later.
        if (context.CallContext is null && _currentTenant is not null && _principalAccessor is not null)
        {
            context.CallContext = AgentCallContext.Capture(_currentTenant, _principalAccessor);
        }

        var resolution = await _toolRegistry.ResolveAsync(allowedToolNames, cancellationToken);

        // sufi-chain#384 slice 3: offer only the tools the bound caller may run, so a hidden tool never
        // reaches the model's tool list. Execution re-checks in InternalMCPTool.
        var permissionChecker = _serviceProvider?.GetService<IPermissionChecker>();
        var offered = new List<IMCPTool>(resolution.Tools.Count);
        foreach (var candidate in resolution.Tools)
        {
            if (await MCPToolOfferFilter.IsOfferedAsync(candidate, context.CallContext, permissionChecker))
            {
                offered.Add(candidate);
            }
            else
            {
                _logger.LogDebug(
                    "MCP tool {ToolName} not offered: the bound caller lacks access (workspace {WorkspaceName}).",
                    candidate.Name,
                    context.WorkspaceName);
            }
        }

        var registeredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tool in offered)
        {
            var refusal = GetRegistrationRefusal(tool);
            if (refusal is not null)
            {
                _logger.LogWarning(
                    "MCP tool {ToolName} was not registered in workspace {WorkspaceName}: {Reason}",
                    tool.Name,
                    context.WorkspaceName,
                    refusal);
                continue;
            }

            if (!registeredNames.Add(tool.Name))
            {
                _logger.LogWarning(
                    "MCP tool {ToolName} was not registered in workspace {WorkspaceName}: a tool with this name is already registered for the turn.",
                    tool.Name,
                    context.WorkspaceName);
                continue;
            }

            var pluginName = ToKernelPluginName(tool.Name);
            if (kernel.Plugins.Any(plugin => plugin.Name == pluginName))
            {
                _logger.LogWarning(
                    "MCP tool {ToolName} was not registered in workspace {WorkspaceName}: its kernel name {PluginName} is already in use.",
                    tool.Name,
                    context.WorkspaceName,
                    pluginName);
                continue;
            }

            var function = KernelFunctionFactory.CreateFromMethod(
                async (KernelArguments arguments, CancellationToken ct) =>
                {
                    var parameters = arguments
                        .Where(argument => argument.Value is not null)
                        .ToDictionary(argument => argument.Key, argument => argument.Value);

                    var parameterKeys = string.Join(",", parameters.Keys.OrderBy(key => key, StringComparer.Ordinal));
                    var anonymousRefusal = MCPToolOfferFilter.AnonymousRefusal(tool, context.CallContext)
                        ?? MCPToolOfferFilter.ScopeRefusal(tool, context.CallContext);
                    if (anonymousRefusal is not null)
                    {
                        // sufi-chain#384 slice 6a: refused calls are audited too; the tool never runs.
                        await McpToolCallAudit.RecordRefusedAsync(
                            _auditor, tool, context, parameters, McpToolCallDecision.Denied, anonymousRefusal);
                        return anonymousRefusal;
                    }

                    foreach (var gate in _gates)
                    {
                        var blockReason = await gate.GetBlockReasonAsync(context, tool.Name, parameters, ct);
                        if (!string.IsNullOrWhiteSpace(blockReason))
                        {
                            _logger.LogInformation(
                                "MCP tool {ToolName} was blocked before execution in workspace {WorkspaceName}.",
                                tool.Name,
                                context.WorkspaceName);
                            await McpToolCallAudit.RecordRefusedAsync(
                                _auditor, tool, context, parameters, McpToolCallDecision.NeedsApproval, blockReason);
                            return blockReason;
                        }
                    }

                    _logger.LogInformation(
                        "Executing MCP tool {ToolName} (Type: {ToolType}, Source: {Source}) in workspace {WorkspaceName}. ParameterKeys={ParameterKeys}",
                        tool.Name,
                        tool.ToolType,
                        tool.Source,
                        context.WorkspaceName,
                        parameterKeys);

                    var stopwatch = Stopwatch.StartNew();
                    try
                    {
                        var result = await tool.ExecuteAsync(context, parameters, ct);
                        stopwatch.Stop();

                        if (result.Success)
                        {
                            _logger.LogInformation(
                                "MCP tool {ToolName} executed successfully in {ExecutionTimeMs}ms (MeasuredMs={MeasuredMs})",
                                tool.Name,
                                result.ExecutionTimeMs,
                                stopwatch.ElapsedMilliseconds);
                        }
                        else
                        {
                            _logger.LogWarning(
                                "MCP tool {ToolName} execution failed in {ExecutionTimeMs}ms: {ErrorMessage}",
                                tool.Name,
                                result.ExecutionTimeMs > 0 ? result.ExecutionTimeMs : stopwatch.ElapsedMilliseconds,
                                result.ErrorMessage);
                        }

                        return result.Success ? result.Result : result.ErrorMessage;
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        stopwatch.Stop();
                        _logger.LogWarning(
                            ex,
                            "MCP tool {ToolName} failed after {ElapsedMilliseconds}ms in workspace {WorkspaceName} and was skipped",
                            tool.Name,
                            stopwatch.ElapsedMilliseconds,
                            context.WorkspaceName);
                        return "This tool is unavailable right now. Continue the answer without it.";
                    }
                },
                new KernelFunctionFromMethodOptions
                {
                    FunctionName = ToKernelFunctionName(tool.Name),
                    Description = tool.Description,
                    Parameters = CreateParameterMetadata(tool.ParameterSchema),
                    AdditionalMetadata = new ReadOnlyDictionary<string, object?>(
                        new Dictionary<string, object?>
                        {
                            [ToolNameMetadataKey] = tool.Name,
                            [EffectMetadataKey] = (tool as IMCPToolEffect)?.Effect ?? AgentActionEffect.Write
                        })
                });

            kernel.Plugins.AddFromFunctions(pluginName, new[] { function });
        }
    }

    /// <summary>
    /// sufi-chain#312 / #314: a tool is registered only when it has a name and a known effect.
    /// Tools that do not declare an effect are refused (fail closed). Returns the refusal, or null.
    /// </summary>
    public static string? GetRegistrationRefusal(IMCPTool tool)
    {
        if (tool is null || string.IsNullOrWhiteSpace(tool.Name))
        {
            return "A tool name is required.";
        }

        if (tool is not IMCPToolEffect declared)
        {
            return "A tool must declare an effect.";
        }

        if (declared.Effect is not (AgentActionEffect.Read or AgentActionEffect.Write))
        {
            return "The tool effect is not Read or Write.";
        }

        return null;
    }

    private static List<KernelParameterMetadata> CreateParameterMetadata(string parameterSchema)
    {
        if (string.IsNullOrWhiteSpace(parameterSchema))
        {
            return new List<KernelParameterMetadata>();
        }

        using var document = JsonDocument.Parse(parameterSchema);
        if (!document.RootElement.TryGetProperty("properties", out var properties) ||
            properties.ValueKind != JsonValueKind.Object)
        {
            return new List<KernelParameterMetadata>();
        }

        var required = ReadRequiredParameters(document.RootElement);
        var parameters = new List<KernelParameterMetadata>();

        foreach (var property in properties.EnumerateObject())
        {
            parameters.Add(new KernelParameterMetadata(property.Name)
            {
                Description = ReadString(property.Value, "description"),
                IsRequired = required.Contains(property.Name),
                ParameterType = GetParameterType(property.Value),
                Schema = KernelJsonSchema.Parse(property.Value.GetRawText())
            });
        }

        return parameters;
    }

    private static HashSet<string> ReadRequiredParameters(JsonElement root)
    {
        if (!root.TryGetProperty("required", out var requiredElement) ||
            requiredElement.ValueKind != JsonValueKind.Array)
        {
            return new HashSet<string>();
        }

        return requiredElement
            .EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString()!)
            .ToHashSet();
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static Type GetParameterType(JsonElement schema)
    {
        var type = ReadString(schema, "type");
        var format = ReadString(schema, "format");

        return type switch
        {
            "boolean" => typeof(bool),
            "integer" => typeof(int),
            "number" => typeof(double),
            "array" => typeof(List<object>),
            "object" => typeof(Dictionary<string, object?>),
            "string" when format == "uuid" => typeof(Guid),
            "string" when format == "date-time" => typeof(DateTime),
            "string" => typeof(string),
            _ => typeof(object)
        };
    }

    private static string ToKernelPluginName(string toolName)
    {
        return "MCP_" + ToKernelFunctionName(toolName);
    }

    private static string ToKernelFunctionName(string toolName)
    {
        return new string(toolName.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
    }
}
