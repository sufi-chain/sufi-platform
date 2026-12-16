using System.Diagnostics;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiAI.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI.Chat;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiAI;

public class AIToolChatExecutor : IAIToolChatExecutor, ITransientDependency
{
    protected IWorkspaceRuntimeConfigurationResolver RuntimeConfigurationResolver { get; }
    protected WorkspaceSyncService WorkspaceSyncService { get; }
    protected IWorkspaceGuardrailService WorkspaceGuardrailService { get; }
    protected IAIUsageRecorder UsageRecorder { get; }
    protected ILogger<AIToolChatExecutor> Logger { get; }
    protected AIToolLoopOptions ToolLoopOptions { get; }
    protected IStringLocalizer<AIResource>? Localizer { get; }
    protected ICancellationTokenProvider CancellationTokenProvider { get; }
    protected ILlmGatewayPolicyReader? GatewayPolicy { get; }

    public AIToolChatExecutor(
        IWorkspaceRuntimeConfigurationResolver runtimeConfigurationResolver,
        WorkspaceSyncService workspaceSyncService,
        IWorkspaceGuardrailService workspaceGuardrailService,
        IAIUsageRecorder usageRecorder,
        ILogger<AIToolChatExecutor>? logger = null,
        IOptions<AIToolLoopOptions>? toolLoopOptions = null,
        IStringLocalizer<AIResource>? localizer = null,
        ICancellationTokenProvider? cancellationTokenProvider = null,
        ILlmGatewayPolicyReader? gatewayPolicy = null)
    {
        ToolLoopOptions = toolLoopOptions?.Value ?? new AIToolLoopOptions();
        Localizer = localizer;
        RuntimeConfigurationResolver = runtimeConfigurationResolver;
        WorkspaceSyncService = workspaceSyncService;
        WorkspaceGuardrailService = workspaceGuardrailService;
        UsageRecorder = usageRecorder;
        Logger = logger ?? NullLogger<AIToolChatExecutor>.Instance;
        // 9.4 (sufi-chain#340): callers that pass no explicit token (the tools and playground paths)
        // still observe the ambient HTTP request-abort token (ABP use-cancellation-tokens skill).
        CancellationTokenProvider = cancellationTokenProvider ?? NullCancellationTokenProvider.Instance;
        GatewayPolicy = gatewayPolicy;
    }

    public virtual async Task<AIPreparedKernel> PrepareKernelAsync(
        string workspaceName,
        bool requiresToolCalling = false,
        CancellationToken cancellationToken = default)
    {
        var configuration = await RuntimeConfigurationResolver.ResolveAsync(
            workspaceName,
            AICapabilityType.ChatCompletion,
            cancellationToken);
        return await PrepareKernelAsync(configuration, requiresToolCalling, cancellationToken);
    }

    public virtual async Task<AIPreparedKernel> PrepareKernelAsync(
        WorkspaceRuntimeConfiguration configuration,
        bool requiresToolCalling = false,
        CancellationToken cancellationToken = default)
    {
        await WorkspaceGuardrailService.EnsureCanExecuteAsync(configuration.Workspace.Id, cancellationToken);
        if (requiresToolCalling && configuration.OpenAIApiMode != OpenAIApiMode.ChatCompletions)
        {
            configuration = configuration.WithOpenAIApiMode(OpenAIApiMode.ChatCompletions);
        }

        RuntimeConfigurationResolver.EnsureReady(configuration, requiresToolCalling);
        var kernel = await WorkspaceSyncService.CreateRequestKernelAsync(configuration, cancellationToken);
        return new AIPreparedKernel
        {
            Kernel = kernel,
            Configuration = configuration
        };
    }

    public virtual async Task<AIToolChatExecutionResult> ExecuteAsync(
        AIToolChatExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        // 9.4 (sufi-chain#340): no wall-clock timer cancels this turn. A supplied token (user Stop, session
        // close) wins; a default token falls back to the ambient provider — HttpContext.RequestAborted on
        // abort, circuit close, or after the shutdown grace period the host aborts in-flight requests — so
        // cancellation reaches the model call and every tool execution below (ABP use-cancellation-tokens).
        cancellationToken = CancellationTokenProvider.FallbackToProvider(cancellationToken);
        var callerToken = cancellationToken;
        var maxRounds = ToolLoopOptions.MaxToolRounds;
        var maxTurnSeconds = ToolLoopOptions.MaxTurnSeconds;
        if (GatewayPolicy != null)
        {
            var policy = await GatewayPolicy.GetAsync(callerToken);
            maxRounds = policy.MaxToolRounds;
            maxTurnSeconds = policy.MaxTurnSeconds;
        }

        CancellationTokenSource? turnTimeout = null;
        if (maxTurnSeconds > 0)
        {
            turnTimeout = CancellationTokenSource.CreateLinkedTokenSource(callerToken);
            turnTimeout.CancelAfter(TimeSpan.FromSeconds(maxTurnSeconds));
            cancellationToken = turnTimeout.Token;
        }

        var kernel = request.Kernel;
        if (kernel == null)
        {
            var prepared = await PrepareKernelAsync(
                request.Configuration,
                request.RequiresToolCalling,
                cancellationToken);
            kernel = prepared.Kernel;
        }

        if (request.ConfigureKernelAsync != null)
        {
            await request.ConfigureKernelAsync(kernel, cancellationToken);
        }

        var chatService = kernel.GetRequiredService<IChatCompletionService>();
        var executionSettings = request.ExecutionSettings;
        if (request.ResponseSchema != null)
        {
            var settings = (OpenAIPromptExecutionSettings)OpenAIPromptExecutionSettings
                .FromExecutionSettings(executionSettings).Clone();
            settings.ResponseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                request.ResponseSchema.Name,
                BinaryData.FromString(request.ResponseSchema.SchemaJson),
                jsonSchemaIsStrict: true);
            executionSettings = settings;
        }
        // sufi-chain#340: bound the turn by tool rounds (a loop guard). 9.4 removed the wall-clock cutoff:
        // a slow model may take as long as it needs. The turn ends only when the caller token (user Stop,
        // HTTP abort, circuit close, shutdown) is cancelled, or the round budget is spent.
        var loopLimit = new AIToolLoopLimitFilter(maxRounds);
        kernel.AutoFunctionInvocationFilters.Add(loopLimit);
        kernel.AutoFunctionInvocationFilters.Add(new AIToolNonRetryableRefusalFilter());
        var stopwatch = Stopwatch.StartNew();
        try
        {
            Microsoft.SemanticKernel.ChatMessageContent response;
            response = request.BufferStreamingResponse
                ? await AIStreamingChatResponseReader.ReadAsync(chatService.GetStreamingChatMessageContentsAsync(
                    request.History, executionSettings, kernel, cancellationToken), cancellationToken)
                : await chatService.GetChatMessageContentAsync(
                    request.History, executionSettings, kernel, cancellationToken);
            stopwatch.Stop();

            if (loopLimit.LimitReached)
            {
                Logger.LogWarning(
                    "AI tool turn hit the tool-round limit. MaxToolRounds={MaxToolRounds}, ElapsedMs={ElapsedMs}",
                    maxRounds, stopwatch.ElapsedMilliseconds);
                var summarized = await TryWriteResultFromCompletedToolsAsync(
                    request, chatService, kernel, executionSettings, cancellationToken);
                if (summarized != null)
                {
                    var summarizedUsage = SemanticKernelChatTokenUsageExtractor.Extract(summarized);
                    await TryRecordAsync(
                        request.Configuration,
                        summarized.ModelId,
                        summarizedUsage,
                        stopwatch.ElapsedMilliseconds,
                        isSuccess: true,
                        cancellationToken: cancellationToken);
                    return new AIToolChatExecutionResult
                    {
                        Response = summarized,
                        Usage = summarizedUsage,
                        LatencyMs = stopwatch.ElapsedMilliseconds,
                        Configuration = request.Configuration
                    };
                }

                return await LimitReachedAsync(request, stopwatch.ElapsedMilliseconds, AIToolLoopFinishReasons.ToolRoundLimit, cancellationToken);
            }

            var usage = SemanticKernelChatTokenUsageExtractor.Extract(response);
            await TryRecordAsync(
                request.Configuration,
                response.ModelId,
                usage,
                stopwatch.ElapsedMilliseconds,
                isSuccess: true,
                cancellationToken: cancellationToken);

            return new AIToolChatExecutionResult
            {
                Response = response,
                Usage = usage,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                Configuration = request.Configuration
            };
        }
        catch (OperationCanceledException) when (turnTimeout is { IsCancellationRequested: true } && !callerToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            Logger.LogWarning(
                "AI tool turn hit the turn timeout. MaxTurnSeconds={MaxTurnSeconds}, ElapsedMs={ElapsedMs}",
                maxTurnSeconds, stopwatch.ElapsedMilliseconds);
            return await LimitReachedAsync(request, stopwatch.ElapsedMilliseconds, AIToolLoopFinishReasons.TimeLimit, callerToken);
        }
        catch (Exception exception) when (exception is not BusinessException)
        {
            stopwatch.Stop();
            // Diagnose protocol pairing without recording prompts, arguments, results, or credentials.
            var pendingCalls = new HashSet<string>(StringComparer.Ordinal);
            var callCount = 0;
            var resultCount = 0;
            var unmatchedResults = 0;
            foreach (var message in request.History)
            {
                foreach (var call in message.Items.OfType<FunctionCallContent>())
                {
                    callCount++;
                    if (message.Role == AuthorRole.Assistant && !string.IsNullOrEmpty(call.Id))
                        pendingCalls.Add(call.Id);
                }
                foreach (var result in message.Items.OfType<FunctionResultContent>())
                {
                    resultCount++;
                    if (string.IsNullOrEmpty(result.CallId) || !pendingCalls.Remove(result.CallId))
                        unmatchedResults++;
                }
            }
            Logger.LogWarning(
                exception,
                "AI tool turn failed. BufferedStream={BufferedStream}, ToolCalls={ToolCalls}, ToolResults={ToolResults}, UnmatchedResults={UnmatchedResults}, PendingCalls={PendingCalls}, ElapsedMs={ElapsedMs}, ExceptionType={ExceptionType}, CallerCancelled={CallerCancelled}",
                request.BufferStreamingResponse, callCount, resultCount, unmatchedResults, pendingCalls.Count,
                stopwatch.ElapsedMilliseconds, exception.GetType().Name, cancellationToken.IsCancellationRequested);
            await TryRecordAsync(
                request.Configuration,
                request.Configuration.ModelId,
                usage: new SufiAITokenUsage(),
                stopwatch.ElapsedMilliseconds,
                isSuccess: false,
                errorMessage: LlmCallFailure.LooksSensitive(exception.Message) ? exception.GetType().Name : exception.Message,
                callerToken);
            throw;
        }
        finally
        {
            turnTimeout?.Dispose();
        }
    }

    /// <summary>
    /// The round guard stops further tool calls. When a tool already returned a result, one answer-only
    /// call writes that result into the chat instead of replacing it with the canned stop sentence.
    /// </summary>
    private async Task<Microsoft.SemanticKernel.ChatMessageContent?> TryWriteResultFromCompletedToolsAsync(
        AIToolChatExecutionRequest request,
        IChatCompletionService chatService,
        Kernel kernel,
        PromptExecutionSettings? executionSettings,
        CancellationToken cancellationToken)
    {
        if (!HasCompletedToolWork(request.History))
        {
            return null;
        }

        var settings = executionSettings is OpenAIPromptExecutionSettings openAi
            ? (OpenAIPromptExecutionSettings)OpenAIPromptExecutionSettings.FromExecutionSettings(openAi).Clone()
            : new OpenAIPromptExecutionSettings();
        settings.ToolCallBehavior = null;
        request.History.AddUserMessage(
            "The tool budget for this turn is spent. Do not call another tool. Reply to the person from the work already done.");

        try
        {
            var answer = await chatService.GetChatMessageContentAsync(
                request.History, settings, kernel, cancellationToken);
            return string.IsNullOrWhiteSpace(answer.Content) ? null : answer;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "The tool-round limit stopped further calls, and the result reply was not written.");
            return null;
        }
    }

    private static bool HasCompletedToolWork(ChatHistory history)
    {
        foreach (var message in history)
        {
            foreach (var result in message.Items.OfType<FunctionResultContent>())
            {
                var text = result.Result?.ToString() ?? string.Empty;
                if (!text.Contains("Tool call limit reached", StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// sufi-chain#340: the turn ends with a visible message instead of looping or hanging. The reply carries
    /// <paramref name="finishReason"/> (<see cref="AIToolLoopFinishReasons"/>) so the turn is not logged as a success.
    /// </summary>
    protected virtual async Task<AIToolChatExecutionResult> LimitReachedAsync(
        AIToolChatExecutionRequest request,
        long latencyMs,
        string finishReason,
        CancellationToken cancellationToken)
    {
        await TryRecordAsync(
            request.Configuration,
            request.Configuration.ModelId,
            new SufiAITokenUsage(),
            latencyMs,
            isSuccess: false,
            errorMessage: AIErrorCodes.ToolLoopLimitReached,
            cancellationToken);
        var text = Localizer?[AIErrorCodes.ToolLoopLimitReached].Value;
        if (string.IsNullOrWhiteSpace(text) || text == AIErrorCodes.ToolLoopLimitReached)
        {
            text = "This took too long, so I stopped. Any changes already shown are kept. Try a smaller request.";
        }

        return new AIToolChatExecutionResult
        {
            Response = new Microsoft.SemanticKernel.ChatMessageContent(
                AuthorRole.Assistant,
                text,
                modelId: request.Configuration.ModelId,
                metadata: new Dictionary<string, object?> { ["FinishReason"] = finishReason }),
            Usage = new SufiAITokenUsage(),
            LatencyMs = latencyMs,
            Configuration = request.Configuration
        };
    }

    /// <summary>Recording usage must never fail the turn (sufi-chain#340).</summary>
    protected virtual async Task TryRecordAsync(
        WorkspaceRuntimeConfiguration configuration,
        string? modelId,
        SufiAITokenUsage usage,
        long latencyMs,
        bool isSuccess,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await RecordAsync(configuration, modelId, usage, latencyMs, isSuccess, errorMessage, cancellationToken);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "AI usage could not be recorded for this tool turn.");
        }
    }

    protected virtual Task RecordAsync(
        WorkspaceRuntimeConfiguration configuration,
        string? modelId,
        SufiAITokenUsage usage,
        long latencyMs,
        bool isSuccess,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        return UsageRecorder.RecordAsync(
            new AIUsageRecord
            {
                Configuration = configuration,
                CapabilityType = AICapabilityType.ChatCompletion,
                ModelId = modelId ?? configuration.ModelId,
                InputTokens = usage.InputTokens,
                OutputTokens = usage.OutputTokens,
                TotalTokens = usage.TotalTokens,
                UsageUnavailableReason = usage.HasUsage ? null : "ProviderDidNotReturnUsage",
                LatencyMs = latencyMs,
                IsSuccess = isSuccess,
                ErrorMessage = errorMessage
            },
            cancellationToken);
    }
}
