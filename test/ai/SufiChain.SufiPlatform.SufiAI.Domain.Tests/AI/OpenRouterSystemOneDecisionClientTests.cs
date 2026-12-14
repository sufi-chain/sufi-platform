using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Provider.OpenRouter;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Domain.Tests.AI;

public class OpenRouterSystemOneDecisionClientTests
{
    [Fact]
    public async Task Successful_decision_logs_input_and_output_tokens_without_the_workspace_output_price()
    {
        using var handler = new StatusHandler(HttpStatusCode.OK, """
            {"answers":{"refund":{"type":"noul","noul":0.98}},"usage":{"input_tokens":476,"output_tokens":70,"cost":0.000019992}}
            """);
        var workspace = CreateWorkspace();
        var route = workspace.AddModelConfiguration(
            AICapabilityType.Decisions,
            "typesafe/jev-1.13",
            apiEndpoint: "https://openrouter.ai/api/v1",
            apiKey: "sk-route",
            inputPrice: 0.042m);
        AIUsageRecord? recorded = null;
        var client = CreateClient(handler, workspace, route, record => recorded = record);

        var result = await client.TryDecideAsync(Request(workspace.Id));

        result.ShouldNotBeNull();
        result.InputTokens.ShouldBe(476);
        result.OutputTokens.ShouldBe(70);
        recorded.ShouldNotBeNull();
        recorded.CapabilityType.ShouldBe(AICapabilityType.Decisions);
        recorded.IsSuccess.ShouldBeTrue();
        recorded.InputTokens.ShouldBe(476);
        recorded.OutputTokens.ShouldBe(70);
        recorded.TotalTokens.ShouldBe(546);
        recorded.Configuration.ModelConfigurationId.ShouldBe(route.Id);
        recorded.Configuration.InputPrice.ShouldBe(0.042m);
        recorded.Configuration.OutputPrice.ShouldBeNull();
        recorded.ReportedCost.ShouldBe(0.000019992m);
        handler.LastUri!.AbsolutePath.ShouldBe("/api/v1/systemone");
    }

    [Fact]
    public async Task Retired_decisions_model_falls_back_to_the_workspace_default_route()
    {
        using var handler = new ScriptedHandler(
            (HttpStatusCode.NotFound, """{"error":{"message":"No endpoints found for inception/mercury-decide."}}"""),
            (HttpStatusCode.OK, """{"answers":{"refund":{"type":"noul","noul":0.5}},"usage":{"input_tokens":10,"output_tokens":4}}"""));
        var workspace = CreateWorkspace();
        var route = workspace.AddModelConfiguration(
            AICapabilityType.Decisions,
            "inception/mercury-decide",
            apiEndpoint: "https://openrouter.ai/api/v1",
            apiKey: "sk-route");
        AIUsageRecord? recorded = null;
        var client = CreateClient(handler, workspace, route, record => recorded = record);

        var result = await client.TryDecideAsync(Request(workspace.Id));

        result.ShouldNotBeNull();
        result.InputTokens.ShouldBe(10);
        result.OutputTokens.ShouldBe(4);
        handler.RequestBodies.Count.ShouldBe(2);
        handler.RequestBodies[0].ShouldContain("inception/mercury-decide");
        handler.RequestBodies[1].ShouldContain("\"model\":\"chat\"");
        handler.RequestBodies[1].ShouldNotContain("mercury-decide");
        recorded.ShouldNotBeNull();
        recorded.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Request_body_omits_a_null_criteria_field_and_keeps_a_real_one()
    {
        var without = OpenRouterSystemOneDecisionClient.SerializeBody(
            "typesafe/jev-1.13",
            "ping",
            new Dictionary<string, SystemOneQuestion>
            {
                ["ready"] = new() { Type = "noul", Instructions = "The state is the word ping." }
            });
        without.ShouldNotContain("criteria");

        var withCriteria = OpenRouterSystemOneDecisionClient.SerializeBody(
            "typesafe/jev-1.13",
            "ping",
            new Dictionary<string, SystemOneQuestion>
            {
                ["ready"] = new()
                {
                    Type = "noul",
                    Instructions = "The state is the word ping.",
                    Criteria = new Dictionary<string, string>
                    {
                        ["true"] = "The state is exactly the word ping.",
                        ["false"] = "The state is anything else."
                    }
                }
            });
        withCriteria.ShouldContain("\"criteria\"");
        withCriteria.ShouldContain("\"true\"");
    }

    [Fact]
    public async Task Failed_decision_logs_an_unsuccessful_row()
    {
        using var handler = new StatusHandler(HttpStatusCode.BadGateway, "{}");
        var workspace = CreateWorkspace();
        var route = workspace.AddModelConfiguration(
            AICapabilityType.Decisions,
            "typesafe/jev-1.13",
            apiKey: "sk-route");
        AIUsageRecord? recorded = null;
        var client = CreateClient(handler, workspace, route, record => recorded = record);

        var result = await client.TryDecideAsync(Request(workspace.Id));

        result.ShouldBeNull();
        recorded.ShouldNotBeNull();
        recorded.IsSuccess.ShouldBeFalse();
        recorded.ErrorMessage.ShouldBe("SystemOneRequestFailed");
        recorded.CapabilityType.ShouldBe(AICapabilityType.Decisions);
        recorded.Configuration.ModelConfigurationId.ShouldBe(route.Id);
    }

    [Fact]
    public async Task A_usage_log_failure_does_not_escape_the_decision_call()
    {
        using var handler = new StatusHandler(HttpStatusCode.Unauthorized, "{}");
        var workspace = CreateWorkspace();
        var route = workspace.AddModelConfiguration(
            AICapabilityType.Decisions,
            "inception/mercury-decide",
            apiKey: "sk-route");
        var client = CreateClient(
            handler,
            workspace,
            route,
            _ => { },
            usageThrows: true);

        var result = await client.TryDecideAsync(Request(workspace.Id));

        result.ShouldBeNull();
    }

    [Fact]
    public async Task Outbound_decision_POST_has_no_fixed_timeout_and_honours_the_caller_token()
    {
        // 9.4 (sufi-chain#340): the CreateClient() default (100s) used to cut slow decision POSTs.
        // The client must carry Timeout.InfiniteTimeSpan, and the caller token must reach SendAsync.
        using var handler = new DelayedHandler(TimeSpan.FromMilliseconds(300), HttpStatusCode.OK, "{}");
        var workspace = CreateWorkspace();
        var route = workspace.AddModelConfiguration(
            AICapabilityType.Decisions,
            "typesafe/jev-1.13",
            apiKey: "sk-route");
        HttpClient? created = null;
        var client = CreateClient(handler, workspace, route, _ => { }, captureClient: c => created = c);

        // The delay is shorter than the old 100s default but proves the request completes without a timer
        // cutting it: the only token is the caller's, and no OperationCanceledException is raised from a timeout.
        using var callerCts = new CancellationTokenSource();
        await client.TryDecideAsync(Request(workspace.Id), callerCts.Token);
        created.ShouldNotBeNull();
        created.Timeout.ShouldBe(Timeout.InfiniteTimeSpan);

        // A cancelled caller cancels the in-flight POST promptly.
        using var cancelling = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Should.ThrowAsync<TaskCanceledException>(async () =>
        {
            using var slow = new DelayedHandler(TimeSpan.FromSeconds(30), HttpStatusCode.OK, "{}");
            var c2 = CreateClient(slow, workspace, route, _ => { });
            await c2.TryDecideAsync(Request(workspace.Id), cancelling.Token);
        });
    }

    private static OpenRouterSystemOneDecisionClient CreateClient(
        HttpMessageHandler handler,
        Workspace workspace,
        AIModelConfiguration route,
        Action<AIUsageRecord> capture,
        Action<HttpClient>? captureClient = null,
        bool usageThrows = false)
    {
        var workspaces = Substitute.For<IWorkspaceRepository>();
        workspaces.FindAsync(workspace.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(workspace);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient().Returns(_ =>
        {
            var httpClient = new HttpClient(handler);
            captureClient?.Invoke(httpClient);
            return httpClient;
        });

        var credentials = Substitute.For<IAICredentialResolver>();
        credentials.DecryptApiKey(Arg.Any<string?>()).Returns(call => call.Arg<string?>());

        var runtime = Substitute.For<IWorkspaceRuntimeConfigurationResolver>();
        runtime.Resolve(workspace, AICapabilityType.Decisions, route, false).Returns(new WorkspaceRuntimeConfiguration
        {
            Workspace = workspace,
            ModelConfiguration = route,
            CapabilityType = AICapabilityType.Decisions,
            Provider = AIProviderType.OpenRouter,
            ModelId = route.ModelId,
            InputPrice = route.InputPrice,
            InputPriceUnit = route.InputPriceUnit,
            OutputPrice = 10m,
            OutputPriceUnit = AIPriceUnit.PerMillionTokens,
            ModelConfigurationId = route.Id,
            IsConfigured = true,
            IsReady = true
        });

        var usage = Substitute.For<IAIUsageRecorder>();
        if (usageThrows)
        {
            usage.RecordAsync(Arg.Do<AIUsageRecord>(capture), Arg.Any<CancellationToken>())
                .Returns(Task.FromException(new InvalidOperationException("usage log failed")));
        }
        else
        {
            usage.RecordAsync(Arg.Do<AIUsageRecord>(capture), Arg.Any<CancellationToken>())
                .Returns(Task.CompletedTask);
        }

        return new OpenRouterSystemOneDecisionClient(
            workspaces,
            factory,
            credentials,
            runtime,
            usage,
            NullLogger<OpenRouterSystemOneDecisionClient>.Instance);
    }

    private static Workspace CreateWorkspace()
    {
        var workspace = new Workspace(Guid.NewGuid(), "decisions", AIProviderType.OpenRouter, "chat");
        workspace.UpdateConfiguration("chat", "sk-workspace", "https://openrouter.ai/api/v1");
        return workspace;
    }

    private static SystemOneDecisionRequest Request(Guid workspaceId)
    {
        return new SystemOneDecisionRequest
        {
            WorkspaceId = workspaceId,
            State = "I was charged twice.",
            Questions = new Dictionary<string, SystemOneQuestion>
            {
                ["refund"] = new() { Type = "noul", Instructions = "Is the customer asking for money back?" }
            }
        };
    }

    private sealed class ScriptedHandler : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status, string Body)> _responses;

        public ScriptedHandler(params (HttpStatusCode Status, string Body)[] responses)
        {
            _responses = new Queue<(HttpStatusCode, string)>(responses);
        }

        public List<string> RequestBodies { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBodies.Add(request.Content == null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken));
            var next = _responses.Dequeue();
            return new HttpResponseMessage(next.Status)
            {
                Content = new StringContent(next.Body, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class StatusHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StatusHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>A provider that answers only after a delay, like a slow decision model.</summary>
    private sealed class DelayedHandler : HttpMessageHandler
    {
        private readonly TimeSpan _delay;
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public DelayedHandler(TimeSpan delay, HttpStatusCode status, string body)
        {
            _delay = delay;
            _status = status;
            _body = body;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(_delay, cancellationToken);
            return new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };
        }
    }
}
