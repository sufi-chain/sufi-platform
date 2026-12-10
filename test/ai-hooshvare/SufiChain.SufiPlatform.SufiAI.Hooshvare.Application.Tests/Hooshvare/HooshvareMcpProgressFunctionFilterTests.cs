using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareMcpProgressFunctionFilterTests
{
    [Theory]
    [InlineData("calendar.list_calendars")]
    [InlineData("calendar.get_current_time")]
    [InlineData("calendar.get_working_hours")]
    [InlineData("calendar.get_free_busy")]
    [InlineData("calendar.find_free_slots")]
    [InlineData("calendar.search_events")]
    [InlineData("calendar.create_event")]
    [InlineData("calendar.move_event")]
    [InlineData("calendar.move_occurrence")]
    [InlineData("calendar.cancel_event")]
    [InlineData("calendar.cancel_occurrence")]
    [InlineData("calendar.test_availability")]
    [InlineData("forms.list_forms")]
    [InlineData("forms.describe_form")]
    [InlineData("forms.query_records")]
    [InlineData("forms.get_record")]
    [InlineData("forms.create_record")]
    [InlineData("forms.update_record")]
    [InlineData("forms.get_designer_catalog")]
    [InlineData("forms.get_definition")]
    [InlineData("forms.create_definition")]
    [InlineData("forms.update_definition")]
    [InlineData("contacts.send_onboarding_otp")]
    [InlineData("contacts.verify_onboarding_otp")]
    [InlineData("contacts.register_onboarded_user")]
    [InlineData("contacts.complete_onboarding")]
    [InlineData("helpdesk.kb.search_project_guidance")]
    [InlineData("cms.get_site_context")]
    [InlineData("cms.list_blocks")]
    [InlineData("cms.list_pages")]
    [InlineData("cms.get_page")]
    [InlineData("cms.get_section")]
    [InlineData("cms.list_tags")]
    [InlineData("cms.media.search")]
    [InlineData("cms.media.describe")]
    [InlineData("cms.media.usage")]
    [InlineData("cms.seo.audit")]
    [InlineData("cms.audit.accessibility")]
    [InlineData("cms.audit.performance")]
    [InlineData("cms.analytics.summary")]
    [InlineData("cms.engagement.pending")]
    [InlineData("cms.patch_page_section")]
    [InlineData("cms.insert_section")]
    [InlineData("cms.save_page_draft")]
    [InlineData("cms.save_translation_draft")]
    [InlineData("cms.seo.save_draft_meta")]
    [InlineData("cms.engagement.draft_reply")]
    [InlineData("cms.media.request_upload")]
    [InlineData("cms.media.propose_generate")]
    [InlineData("cms.media.promote_attachment")]
    [InlineData("cms.propose_style_change")]
    [InlineData("cms.save_site_draft")]
    [InlineData("cms.propose_css_cleanup")]
    [InlineData("cms.redirect.propose")]
    [InlineData("cms.import_from_url")]
    public async Task Registered_Tool_Progress_Should_Resolve_Specific_Activity_In_Every_Culture(string toolName)
    {
        var (kernel, function, progress) = await RegisterToolAsync(toolName);

        // Invoke the plugin's cloned function through the real registrar/filter pipeline.
        await kernel.InvokeAsync(function);

        progress.Count.ShouldBe(2);
        progress[0].Stage.ShouldBe(HooshvareTurnProgressStages.CallingTool);
        progress[0].Status.ShouldBe(HooshvareTurnProgressStatuses.Started);
        progress[1].Stage.ShouldBe(HooshvareTurnProgressStages.ToolResult);
        progress[1].Status.ShouldBe(HooshvareTurnProgressStatuses.Succeeded);
        foreach (var step in progress)
        {
            step.ToolName.ShouldBe(toolName);
            foreach (var culture in new[] { "en", "fa", "ar", "es" })
            {
                using var stream = typeof(HooshvareMcpProgressFunctionFilterTests).Assembly
                    .GetManifestResourceStream($"ChatPublic.{culture}.json");
                stream.ShouldNotBeNull();
                using var document = JsonDocument.Parse(stream!);
                var texts = document.RootElement.GetProperty("texts");
                var key = "Messenger:AiActivity:" + step.ToolName;
                texts.TryGetProperty(key, out var activity).ShouldBeTrue($"Missing {culture}: {key}");
                activity.GetString().ShouldNotBeNullOrWhiteSpace();
                activity.GetString().ShouldNotBe(key);
                activity.GetString().ShouldNotBe(texts.GetProperty("Messenger:AiProgressLookingUp").GetString());
            }
        }
    }

    [Fact]
    public async Task Failed_Tool_Progress_Should_Keep_Original_Name()
    {
        var (kernel, function, progress) = await RegisterToolAsync("calendar.search_events", fails: true);

        var result = await kernel.InvokeAsync(function);

        result.ToString().ShouldBe("This tool is unavailable right now. Continue the answer without it.");
        progress.Count.ShouldBe(2);
        progress[1].Stage.ShouldBe(HooshvareTurnProgressStages.ToolResult);
        progress[1].Status.ShouldBe(HooshvareTurnProgressStatuses.Succeeded);
        progress.ShouldAllBe(step => step.ToolName == "calendar.search_events");
    }

    [Fact]
    public async Task External_Tool_Should_Keep_Qualified_Registry_Name()
    {
        const string toolName = "external.support-server.search_articles";
        var (kernel, function, progress) = await RegisterToolAsync(toolName);

        await kernel.InvokeAsync(function);

        progress.Count.ShouldBe(2);
        progress.ShouldAllBe(step => step.ToolName == toolName);
    }

    [Theory]
    [InlineData(null, "lookup")]
    [InlineData("Custom", "Custom.lookup")]
    public async Task Non_Mcp_Function_Should_Keep_Existing_Name_Fallback(string? pluginName, string expectedName)
    {
        var kernel = Kernel.CreateBuilder().Build();
        var progress = AttachReporter(kernel);
        var function = KernelFunctionFactory.CreateFromMethod(() => "ok", functionName: "lookup");
        if (pluginName is not null)
        {
            function = kernel.Plugins.AddFromFunctions(pluginName, new[] { function })["lookup"];
        }

        await kernel.InvokeAsync(function);

        progress.Count.ShouldBe(2);
        progress.ShouldAllBe(step => step.ToolName == expectedName);
    }

    private static async Task<(Kernel Kernel, KernelFunction Function, List<HooshvareTurnProgressDto> Progress)>
        RegisterToolAsync(string toolName, bool fails = false)
    {
        // Registration refuses a tool that does not declare Read or Write.
        var tool = Substitute.For<IMCPTool, IMCPToolEffect>();
        tool.Name.Returns(toolName);
        tool.Description.Returns("Test tool");
        tool.ParameterSchema.Returns("{\"type\":\"object\",\"properties\":{}}");
        var declared = (IMCPToolEffect)tool;
        declared.Effect.Returns(AgentActionEffect.Write);
        declared.IsReadOnly.Returns(false);
        tool.ExecuteAsync(Arg.Any<WorkspaceContext>(), Arg.Any<Dictionary<string, object?>>(),
                Arg.Any<CancellationToken>())
            .Returns(_ => fails
                ? Task.FromException<MCPToolExecutionResult>(new InvalidOperationException("Tool failed"))
                : Task.FromResult(MCPToolExecutionResult.CreateSuccess("ok", 0)));
        var registry = Substitute.For<IMCPToolRegistry>();
        registry.ResolveAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new MCPToolResolutionResult { Tools = [tool] });
        var kernel = Kernel.CreateBuilder().Build();
        var progress = AttachReporter(kernel);
        var registrar = new MCPKernelToolRegistrar(
            registry,
            Array.Empty<IMcpToolDecisionGate>(),
            NullLogger<MCPKernelToolRegistrar>.Instance);

        // sufi-chain#384 slice 4: tools are offered only to a bound caller; anonymous turns get only allowlisted tools.
        var userId = Guid.NewGuid();
        var principal = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
            new[] { new System.Security.Claims.Claim(Volo.Abp.Security.Claims.AbpClaimTypes.UserId, userId.ToString()) }, "test"));
        await registrar.RegisterToolsAsync(
            kernel,
            new WorkspaceContext { WorkspaceName = "test", CallContext = AgentCallContext.ForUser(null, userId, principal) },
            [toolName]);

        return (kernel, kernel.Plugins.Single().Single(), progress);
    }

    private static List<HooshvareTurnProgressDto> AttachReporter(Kernel kernel)
    {
        var progress = new List<HooshvareTurnProgressDto>();
        var reporter = Substitute.For<IHooshvareTurnProgressReporter>();
        reporter.ReportAsync(Arg.Any<HooshvareTurnProgressDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                progress.Add(call.Arg<HooshvareTurnProgressDto>());
                return Task.CompletedTask;
            });
        kernel.FunctionInvocationFilters.Add(new HooshvareMcpProgressFunctionFilter(reporter));
        return progress;
    }
}
