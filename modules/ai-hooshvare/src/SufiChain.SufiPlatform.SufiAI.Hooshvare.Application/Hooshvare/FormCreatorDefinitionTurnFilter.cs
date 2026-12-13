using Microsoft.SemanticKernel;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// V247: creating or updating the form definition is the last step of a Form Creator build.
/// The model's closing reply after that tool is what left the wizard on "Working on your reply".
/// </summary>
public sealed class FormCreatorDefinitionTurnFilter : IAutoFunctionInvocationFilter
{
    public async Task OnAutoFunctionInvocationAsync(
        AutoFunctionInvocationContext context,
        Func<AutoFunctionInvocationContext, Task> next)
    {
        await next(context);
        if (IsDefinitionTool(context.Function))
        {
            context.Terminate = true;
        }
    }

    private static bool IsDefinitionTool(KernelFunction function)
    {
        var name = function.Name;
        if (function.Metadata.AdditionalProperties.TryGetValue(
                MCPKernelToolRegistrar.ToolNameMetadataKey, out var original) &&
            original is string toolName && !string.IsNullOrWhiteSpace(toolName))
        {
            name = toolName;
        }

        return string.Equals(name, "forms.create_definition", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "forms.update_definition", StringComparison.OrdinalIgnoreCase);
    }
}
