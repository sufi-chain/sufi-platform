using System.Text.Json;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiForms.Data;
using SufiChain.SufiPlatform.SufiForms.Hooshvare;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Mcp;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormCreatorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Conversation_requires_the_reply_schema_in_discovery_and_proposal(bool prepareProposal)
    {
        var turnId = Guid.NewGuid();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var schema = call.Arg<HooshvareRuntimeRequestDto>().ResponseSchema;
            call.Arg<HooshvareRuntimeRequestDto>().ProgressTurnId.ShouldBe(turnId);
            call.Arg<HooshvareRuntimeRequestDto>().PersistChatSession.ShouldBe(true);
            schema.ShouldNotBeNull();
            schema.Name.ShouldBe("form_creator_reply");
            using var json = JsonDocument.Parse(schema.SchemaJson);
            json.RootElement.GetProperty("required").EnumerateArray().Select(x => x.GetString())
                .ShouldBe(new[] { "message", "proposal" });
            json.RootElement.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
            json.RootElement.GetProperty("properties").GetProperty("proposal").GetProperty("type")
                .EnumerateArray().Select(x => x.GetString()).ShouldBe(new[] { "string", "null" });
            return new HooshvareRuntimeResultDto { Message = "{\"message\":\"Ready\",\"proposal\":null}", FinishReason = "stop" };
        });
        await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new() { Message = "Design a form", PrepareProposal = prepareProposal, ProgressTurnId = turnId });
    }

    [Fact]
    public async Task Length_truncated_reply_keeps_the_message_and_partial_proposal()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto
            {
                Message = "{\"message\":\"Ready\",\"proposal\":\"Partial proposal\"}", FinishReason = "length"
            });
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true });
        reply.Message.ShouldBe("Ready");
        reply.Proposal.ShouldBe("Partial proposal");
    }

    [Fact]
    public async Task Truncated_json_keeps_the_message()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "```json\n{\"message\":\"Which fields?\"" });
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true });
        reply.Message.ShouldBe("Which fields?");
        reply.Proposal.ShouldBeNull();
    }

    [Fact]
    public async Task Content_filter_is_still_rejected()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto
            {
                Message = "{\"message\":\"Ready\",\"proposal\":\"Partial proposal\"}", FinishReason = "content_filter"
            });
        var error = await Should.ThrowAsync<BusinessException>(() =>
            new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
                .ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true }));
        error.Code.ShouldBe("SufiForms:CreatorInvalidReply");
    }

    [Theory]
    [InlineData("{\"message\":\"Ready\",\"proposal\":\"# Form\\n- Email\"}")]
    [InlineData(" \n```json\n{\"message\":\"Ready\",\"proposal\":\"# Form\\n- Email\"}\n``` \n")]
    [InlineData("```JSON\r\n{\"Message\":\"Ready\",\"Proposal\":\"# Form\\n- Email\"}\r\n```")]
    [InlineData("```\n{\"message\":\"Ready\",\"proposal\":\"# Form\\n- Email\"}\n```")]
    public async Task Complete_reply_envelopes_preserve_proposal_markdown(string response)
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = response });
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true });
        reply.Message.ShouldBe("Ready");
        reply.Proposal.ShouldBe("# Form\n- Email");
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"proposal\":\"Unapproved form\"}")]
    [InlineData("{\"message\":\" \"}")]
    [InlineData("{\"message\":\"Ready\",\"proposal\":{\"fields\":[]}}")]
    [InlineData("Here is the form: {\"message\":\"Ready\"}")]
    [InlineData("Which fields should the form contain?")]
    [InlineData("I am 64, Display: unrelated fragments")]
    [InlineData("```json\n{\"message\":\"One\"}\n{\"message\":\"Two\"}\n```")]
    [InlineData("```text\n{\"message\":\"Ready\"}\n```")]
    public async Task Invalid_reply_does_not_replay_tools_or_accept_a_proposal(string response)
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var forms = Substitute.For<IFormDefinitionAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = response });
        var error = await Should.ThrowAsync<BusinessException>(() => new AuthorizedCreator(runtime, forms)
            .ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true }));
        error.Code.ShouldBe("SufiForms:CreatorInvalidReply");
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Oversized_message_is_rejected()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = JsonSerializer.Serialize(new
            {
                message = new string('x', 32001),
                proposal = (string?)null
            }) });
        var error = await Should.ThrowAsync<BusinessException>(() =>
            new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
                .ConverseAsync(new() { Message = "Prepare proposal" }));
        error.Code.ShouldBe("SufiForms:CreatorInvalidReply");
    }

    [Fact]
    public async Task Oversized_proposal_is_trimmed_instead_of_failing_the_turn()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = JsonSerializer.Serialize(new
            {
                message = "Ready",
                proposal = new string('x', 32001)
            }) });
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new() { Message = "Prepare proposal" });
        reply.Message.ShouldBe("Ready");
        reply.Proposal!.Length.ShouldBe(32000);
    }

    [Fact]
    public async Task Assistant_history_uses_the_json_reply_contract_without_inventing_a_proposal()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var history = call.Arg<HooshvareRuntimeRequestDto>().ConversationHistory;
                history[0].Role.ShouldBe("user");
                history[0].Content.ShouldBe("Registration");
                history[1].Role.ShouldBe("assistant");
                using var envelope = JsonDocument.Parse(history[1].Content);
                envelope.RootElement.GetProperty("message").GetString().ShouldBe("Which fields?\nName or email?");
                envelope.RootElement.GetProperty("proposal").ValueKind.ShouldBe(JsonValueKind.Null);
                return new HooshvareRuntimeResultDto { Message = "{\"message\":\"Ready\",\"proposal\":null}" };
            });
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>()).ConverseAsync(new()
        {
            Message = "Email", History =
            [
                new() { Content = "Registration" },
                new() { IsAssistant = true, Content = "Which fields?\nName or email?" }
            ]
        });
        reply.Proposal.ShouldBeNull();
    }

    [Fact]
    public async Task Conversation_forwards_the_selected_model_to_the_runtime_policy()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var model = Guid.NewGuid();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "{\"message\":\"Ready\"}" });
        await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>()).ConverseAsync(
            new() { Message = "Prepare proposal", ModelConfigurationId = model });
        await runtime.Received(1).SendAsync(
            Arg.Is<HooshvareRuntimeRequestDto>(request => request.ModelConfigurationId == model), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Premature_response_is_reported_as_recoverable_without_replaying_the_turn()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<HooshvareRuntimeResultDto>(
                new HttpIOException(HttpRequestError.ResponseEnded, "response ended")));
        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new AuthorizedCreator(runtime, forms).ConverseAsync(new() { Message = "Prepare proposal", PrepareProposal = true }));
        exception.Code.ShouldBe("SufiForms:CreatorResponseInterrupted");
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    private static CreateUpdateFormDefinitionDto Definition() => new()
    {
        Key = "registration", Name = "Registration", DisplayName = "Registration",
        Fields = [new() { Name = "email", DisplayName = "Email", FieldType = FormFieldType.Email, IsRequired = true }]
    };

    [Fact]
    public async Task Tool_cannot_build_from_chat_confirmation_or_without_server_scope()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var tool = new FormDesignerMcpAppService(forms);
        await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(Definition()));
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Scope_allows_one_matching_operation_and_never_persists_inside_tool()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var tool = new FormDesignerMcpAppService(forms);
        using (var editScope = new FormCreatorBuildScope(Guid.NewGuid()))
            await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(Definition()));
        using (var scope = new FormCreatorBuildScope(null))
        {
            var input = Definition();
            await tool.CreateDefinitionAsync(input);
            scope.Definition.ShouldBeSameAs(input);
            await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(Definition()));
            await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
        }
        await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(Definition()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_discards_supplied_field_ids_and_still_requires_confirmation(bool emptyId)
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var tool = new FormDesignerMcpAppService(forms);
        var input = Definition();
        var suppliedId = emptyId ? Guid.Empty : Guid.NewGuid();
        input.Fields[0].Id = suppliedId;
        input.Fields.Add(new() { Id = suppliedId, Name = "notes", DisplayName = "Notes", FieldType = FormFieldType.Text });

        using (var scope = new FormCreatorBuildScope(null))
        {
            await tool.CreateDefinitionAsync(input);
            scope.Definition.ShouldBeSameAs(input);
            scope.Definition!.Fields.ShouldAllBe(field => field.Id == null);
            scope.Definition.Fields.Select(field => field.Name).ShouldBe(new[] { "email", "notes" });
        }

        input.Fields[0].Id = suppliedId;
        var exception = await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(input));
        exception.Code.ShouldBe("SufiForms:CreatorConfirmationRequired");
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
        await forms.DidNotReceiveWithAnyArgs().UpdateAsync(default, default!);
    }

    [Fact]
    public async Task Independent_execution_contexts_do_not_share_build_capabilities()
    {
        async Task<string> Build(string key)
        {
            using var scope = new FormCreatorBuildScope(null);
            await Task.Yield();
            var input = Definition();
            input.Key = key;
            await new FormDesignerMcpAppService(Substitute.For<IFormDefinitionAppService>()).CreateDefinitionAsync(input);
            return scope.Definition!.Key;
        }
        (await Task.WhenAll(Build("one"), Build("two"))).ShouldBe(new[] { "one", "two" });
        Should.Throw<BusinessException>(() => FormCreatorBuildScope.Stage(null, Definition()));
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("[]")]
    [InlineData("{\"unknownFeature\":true}")]
    [InlineData("{\"min\":10,\"max\":1}")]
    [InlineData("{\"options\":null}")]
    public async Task Invalid_options_never_stage_a_definition(string options)
    {
        using var scope = new FormCreatorBuildScope(null);
        var input = Definition();
        input.Fields[0].OptionsJson = options;
        await Should.ThrowAsync<BusinessException>(() =>
            new FormDesignerMcpAppService(Substitute.For<IFormDefinitionAppService>()).CreateDefinitionAsync(input));
        scope.Definition.ShouldBeNull();
    }

    [Theory]
    [InlineData("[]", "OptionsMustBeObject")]
    [InlineData("{\"privateUnknownProperty\":\"private-value\"}", "OptionsJsonMalformedOrUnsupportedPropertyOrValue")]
    [InlineData("{\"min\":10,\"max\":1}", "MinGreaterThanMax")]
    [InlineData("{\"rows\":0}", "RowsMustBePositive")]
    [InlineData("{\"options\":null}", "NullChoices")]
    public async Task Rejected_definition_logs_rule_and_field_index_without_form_content(string options, string rule)
    {
        using var scope = new FormCreatorBuildScope(null);
        var input = Definition();
        input.Fields[0].Name = "private-field-name";
        input.Fields[0].OptionsJson = options;
        var logger = Substitute.For<ILogger<FormDesignerMcpAppService>>();
        var tool = new FormDesignerMcpAppService(Substitute.For<IFormDefinitionAppService>(), logger);

        var exception = await Should.ThrowAsync<BusinessException>(() => tool.CreateDefinitionAsync(input));

        exception.Code.ShouldBe("SufiForms:CreatorInvalidDefinition");
        exception.Data["ValidationRule"].ShouldBe(rule);
        exception.Data["FieldIndex"].ShouldBe(0);
        scope.Definition.ShouldBeNull();
        var warnings = logger.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(ILogger.Log) &&
                           call.GetArguments()[0] is LogLevel.Warning)
            .Select(call => call.GetArguments()[2]?.ToString()).ToArray();
        warnings.ShouldContain(message => message != null && message.Contains(rule) && message.Contains("FieldIndex=0"));
        var messages = string.Join("\n", warnings);
        messages.ShouldNotContain("private-field-name");
        messages.ShouldNotContain("privateUnknownProperty");
        messages.ShouldNotContain("private-value");
    }

    [Fact]
    public async Task Catalog_covers_every_enum_type_and_actual_indexing_rules()
    {
        var catalog = await new FormDesignerMcpAppService(Substitute.For<IFormDefinitionAppService>()).GetDesignerCatalogAsync();
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(catalog));
        var types = json.RootElement.GetProperty("FieldTypes").EnumerateArray().ToArray();
        types.Length.ShouldBe(Enum.GetValues<FormFieldType>().Length);
        foreach (var row in types)
            row.GetProperty("IsIndexable").GetBoolean().ShouldBe(FormField.IsIndexableType((FormFieldType)row.GetProperty("Value").GetInt32()));
    }

    [Fact]
    public async Task Provider_failure_after_tool_staging_still_saves_the_validated_draft()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var saved = new FormDefinitionDto { Id = Guid.NewGuid(), Key = "registration" };
        forms.CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>()).Returns(saved);
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                await new FormDesignerMcpAppService(forms).CreateDefinitionAsync(Definition());
                return await Task.FromException<HooshvareRuntimeResultDto>(new InvalidOperationException("provider failed after tool"));
            });
        var result = await new AuthorizedCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved requirements" });
        result.ShouldBeSameAs(saved);
        await forms.Received(1).CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>());
    }

    [Fact]
    public async Task Build_uses_current_proposal_and_returns_persisted_identity_not_model_claims()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var saved = new FormDefinitionDto { Id = Guid.NewGuid(), Key = "registration" };
        var model = Guid.NewGuid();
        var turnId = Guid.NewGuid();
        forms.CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>()).Returns(saved);
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                call.Arg<HooshvareRuntimeRequestDto>().MetadataJson.ShouldContain("Manually revised proposal");
                call.Arg<HooshvareRuntimeRequestDto>().ModelConfigurationId.ShouldBe(model);
                call.Arg<HooshvareRuntimeRequestDto>().ProgressTurnId.ShouldBe(turnId);
                call.Arg<HooshvareRuntimeRequestDto>().ResponseSchema.ShouldBeNull();
                await new FormDesignerMcpAppService(forms).CreateDefinitionAsync(Definition());
                return new HooshvareRuntimeResultDto { Message = "a fabricated identity" };
            });
        var result = await new AuthorizedCreator(runtime, forms).BuildAsync(new()
            { Confirmed = true, Proposal = "Manually revised proposal", ModelConfigurationId = model, ProgressTurnId = turnId });
        result.ShouldBeSameAs(saved);
        await forms.Received(1).CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>());
    }

    [Theory]
    [InlineData("ended", false)]
    [InlineData("ended", true)]
    [InlineData("network", true)]
    [InlineData("timeout", true)]
    [InlineData("cancelled-timeout", true)]
    public async Task Interrupted_build_preserves_atomicity_and_does_not_replay(string failure, bool stage)
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        Exception cause = failure switch
        {
            "ended" => new HttpIOException(HttpRequestError.ResponseEnded, "incomplete body"),
            "network" => new HttpRequestException("connection lost"),
            "timeout" => new TimeoutException(),
            _ => new TaskCanceledException("request timeout", new TimeoutException())
        };
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(async _ =>
            {
                if (stage) await new FormDesignerMcpAppService(forms).CreateDefinitionAsync(Definition());
                return await Task.FromException<HooshvareRuntimeResultDto>(cause);
            });
        if (stage)
        {
            var saved = new FormDefinitionDto { Id = Guid.NewGuid(), Key = "registration" };
            forms.CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>()).Returns(saved);
            var result = await new AuthorizedCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved" });
            result.ShouldBeSameAs(saved);
            await forms.Received(1).CreateAsync(Arg.Any<CreateUpdateFormDefinitionDto>());
        }
        else
        {
            var error = await Should.ThrowAsync<BusinessException>(() =>
                new AuthorizedCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved" }));
            error.Code.ShouldBe(failure.Contains("timeout")
                ? "SufiForms:CreatorResponseTimedOut" : "SufiForms:CreatorResponseInterrupted");
            await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
            await forms.DidNotReceiveWithAnyArgs().UpdateAsync(default, default!);
        }
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
        // The failed request must not leave ambient permission to invoke a build tool.
        await Should.ThrowAsync<BusinessException>(() => new FormDesignerMcpAppService(forms).CreateDefinitionAsync(Definition()));
    }

    [Fact]
    public async Task Caller_cancellation_is_not_misreported_as_provider_timeout()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromCanceled<HooshvareRuntimeResultDto>(new CancellationToken(true)));
        await Should.ThrowAsync<OperationCanceledException>(() =>
            new AuthorizedCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved" }));
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Confirmation_is_required_before_runtime_and_empty_tool_result_cannot_claim_success()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var service = new AuthorizedCreator(runtime, forms);
        await Should.ThrowAsync<BusinessException>(() => service.BuildAsync(new() { Proposal = "Create it" }));
        await runtime.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "Done" });
        await Should.ThrowAsync<BusinessException>(() => service.BuildAsync(new() { Proposal = "Create it", Confirmed = true }));
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Edit_preserves_existing_ids_and_rejects_published_forms()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var id = Guid.NewGuid();
        var fieldId = Guid.NewGuid();
        var current = new FormDefinitionDto
        {
            Id = id, Key = "registration", PublishState = FormPublishState.Draft,
            Fields = [new() { Id = fieldId, Name = "email", FieldType = FormFieldType.Email }]
        };
        forms.GetAsync(id).Returns(current);
        var input = Definition();
        input.Fields[0].Id = fieldId;
        using (var scope = new FormCreatorBuildScope(id))
        {
            await new FormDesignerMcpAppService(forms).UpdateDefinitionAsync(id, input);
            scope.Definition!.Fields[0].Id.ShouldBe(fieldId);
        }
        current.PublishState = FormPublishState.Published;
        using var deniedScope = new FormCreatorBuildScope(id);
        await Should.ThrowAsync<BusinessException>(() => new FormDesignerMcpAppService(forms).UpdateDefinitionAsync(id, input));
        deniedScope.Definition.ShouldBeNull();
    }

    [Fact]
    public void Proposal_strips_reasoning_from_the_message_field_and_keeps_a_real_type()
    {
        const string proposal = """
            | Field | Type | Required |
            | --- | --- | --- |
            | Full Name | Text | Yes |
            | Message | I'm not sure whether this should be a long text or a short text field because the user said message and I need to think about which widget is clearer for visitors | Yes |
            """;
        var clean = FormCreatorProposalSanitizer.SanitizeProposal(proposal);
        clean.ShouldNotContain("not sure");
        clean.ShouldNotContain("I need to think");
        var fields = FormCreatorProposalSanitizer.Fields(clean);
        fields.ShouldContain(field => field.Name == "Full Name" && field.Type == "Text");
        fields.ShouldContain(field => field.Name == "Message" && field.Type == "Long text");
        fields.ShouldAllBe(field => FormCreatorProposalSanitizer.IsAcceptableType(field.Type));
    }

    [Fact]
    public void Raw_reply_drops_a_thinking_block_before_the_proposal_json()
    {
        var raw = "<think>The user wants a contact form. I should ask myself whether message is long text.</think>\n{\"message\":\"Ready\",\"proposal\":\"| Field | Type |\\n| --- | --- |\\n| Email | Email |\"}";
        var unwrapped = FormCreatorProposalSanitizer.SanitizeRaw(raw);
        unwrapped.ShouldNotContain("<think>");
        unwrapped.ShouldContain("\"proposal\"");
        unwrapped.TrimStart().StartsWith("{").ShouldBeTrue();
    }

    [Fact]
    public void SeedPrompt_DoesNotContainVerbatimConversationalReplyExample()
    {
        foreach (var prompt in FormCreatorHooshvareSeedTexts.Texts.SystemPrompt.Values)
        {
            prompt.ShouldNotContain("conversational reply");
        }
    }

    [Fact]
    public async Task Converse_DoesNotSurfaceExamplePlaceholderAsBubble()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto
            {
                Message = "{\"message\":\"conversational reply\",\"proposal\":null}"
            });
        var error = await Should.ThrowAsync<BusinessException>(() =>
            new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
                .ConverseAsync(new() { Message = "What form do you need?" }));
        error.Code.ShouldBe("SufiForms:CreatorInvalidReply");
    }

    [Fact]
    public async Task BuildAsync_WhenToolNotCalled_ThrowsCreatorNoDefinition_NoPersist()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "I did not call the tool" });
        var error = await Should.ThrowAsync<BusinessException>(() =>
            new AuthorizedCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved requirements" }));
        error.Code.ShouldBe("SufiForms:CreatorNoDefinition");
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
        await forms.DidNotReceiveWithAnyArgs().UpdateAsync(default, default!);
    }

    [Fact]
    public async Task Review_from_history_does_not_call_the_model_when_key_fields_are_missing()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new()
            {
                PrepareProposal = true,
                Message = "",
                History = [new() { Content = "hello" }]
            });

        reply.Proposal.ShouldBeNull();
        reply.Missing.ShouldBe(new List<string> { FormCreatorKeyFields.Purpose, FormCreatorKeyFields.Fields });
        await runtime.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Review_from_history_asks_the_model_with_no_new_user_turn_and_still_returns_a_proposal()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        const string conversation = "a short contact form with three fields: name, email, message";
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var request = call.Arg<HooshvareRuntimeRequestDto>();
                request.Message.ShouldBe(FormCreatorKeyFields.ReviewInstruction);
                request.ConversationHistory.Count.ShouldBe(1);
                request.ConversationHistory[0].Role.ShouldBe("user");
                request.ConversationHistory[0].Content.ShouldBe(conversation);
                request.MetadataJson.ShouldContain("\"phase\":\"proposal\"");
                return new HooshvareRuntimeResultDto { Message = "{\"message\":\"Ready\",\"proposal\":null}" };
            });

        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new()
            {
                PrepareProposal = true,
                Message = "   ",
                History = [new() { Content = conversation }]
            });

        reply.Proposal.ShouldNotBeNull();
        reply.Proposal.ShouldContain(conversation);
        reply.Missing.ShouldBeEmpty();
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Review_from_history_keeps_the_model_proposal()
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "{\"message\":\"Ready\",\"proposal\":\"# Contact\\n- Name\"}" });

        var reply = await new AuthorizedCreator(runtime, Substitute.For<IFormDefinitionAppService>())
            .ConverseAsync(new()
            {
                PrepareProposal = true,
                History = [new() { Content = "a short contact form with three fields: name, email, message" }]
            });

        reply.Proposal.ShouldBe("# Contact\n- Name");
        reply.Missing.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("hello", true, true)]
    [InlineData("I need a contact form for new customers", false, true)]
    [InlineData("a short contact form with three fields: name, email, message", false, false)]
    public void Key_fields_are_only_purpose_and_fields(string text, bool missingPurpose, bool missingFields)
    {
        var missing = FormCreatorKeyFields.Missing([text]);
        missing.Contains(FormCreatorKeyFields.Purpose).ShouldBe(missingPurpose);
        missing.Contains(FormCreatorKeyFields.Fields).ShouldBe(missingFields);
    }

    [Fact]
    public async Task BuildAsync_WhenRuntimeHangs_TimesOut()
    {
        var forms = Substitute.For<IFormDefinitionAppService>();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call => new TaskCompletionSource<HooshvareRuntimeResultDto>().Task);
        var error = await Should.ThrowAsync<BusinessException>(() =>
            new FastTimeoutCreator(runtime, forms).BuildAsync(new() { Confirmed = true, Proposal = "Approved requirements" }));
        error.Code.ShouldBe("SufiForms:CreatorResponseTimedOut");
        await forms.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    // These tests isolate orchestration and tool boundaries. Host permission interception needs integration validation.
    private class AuthorizedCreator(IHooshvareRuntimeAppService runtime, IFormDefinitionAppService forms)
        : FormCreatorAppService(Substitute.For<IPlatformHooshvareResolver>(), runtime, forms)
    {
        protected override Task CheckOperationAsync(Guid? id) => Task.CompletedTask;
    }

    private sealed class FastTimeoutCreator(IHooshvareRuntimeAppService runtime, IFormDefinitionAppService forms)
        : AuthorizedCreator(runtime, forms)
    {
        protected override TimeSpan CreatorRuntimeTimeout => TimeSpan.FromMilliseconds(40);
    }
}
