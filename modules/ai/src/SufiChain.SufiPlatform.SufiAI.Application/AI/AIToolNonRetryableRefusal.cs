using Microsoft.SemanticKernel;

namespace SufiChain.SufiPlatform.SufiAI;

/// <summary>
/// Configuration refusals (feature off, permission, agent fill disabled) must end the tool loop.
/// The model must not retry the same tool until MaxToolRounds.
/// </summary>
public static class AIToolNonRetryableRefusal
{
    public static readonly string[] Markers =
    [
        "SufiForms:AgentFillDisabled",
        "AgentFillDisabled",
        "Feature is disabled",
        "AgentCall:AnonymousNotAllowed",
        "AgentCall:AgentScopeReadOnly",
        "AbpAuthorization"
    ];

    public static bool Matches(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        foreach (var marker in Markers)
        {
            if (text.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool Matches(FunctionResult? result) =>
        Matches(result?.ToString()) || Matches(result?.GetValue<string>());
}

public sealed class AIToolNonRetryableRefusalFilter : IAutoFunctionInvocationFilter
{
    public bool Stopped { get; private set; }

    public async Task OnAutoFunctionInvocationAsync(
        AutoFunctionInvocationContext context,
        Func<AutoFunctionInvocationContext, Task> next)
    {
        await next(context);
        if (!AIToolNonRetryableRefusal.Matches(context.Result))
        {
            return;
        }

        Stopped = true;
        context.Terminate = true;
    }
}
