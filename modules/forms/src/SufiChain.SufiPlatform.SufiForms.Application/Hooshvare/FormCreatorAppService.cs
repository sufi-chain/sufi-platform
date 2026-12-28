using System.Text.Json;

using System.Net.Http;

using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Logging;

using Microsoft.Extensions.Logging.Abstractions;

using SufiChain.SufiPlatform.Application.Services;

using SufiChain.SufiPlatform.SufiAI;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiForms.Enums;

using SufiChain.SufiPlatform.SufiForms.Forms;

using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

using SufiChain.SufiPlatform.SufiForms.Permissions;

using Volo.Abp;



namespace SufiChain.SufiPlatform.SufiForms.Hooshvare;



[Authorize(SufiFormsPermissions.Forms.Default)]

public partial class FormCreatorAppService : SufiApplicationService, IFormCreatorAppService

{

    private readonly IPlatformHooshvareResolver? _resolver;

    private readonly IHooshvareRuntimeAppService? _runtime;

    private readonly IFormDefinitionAppService _forms;

    private readonly ILogger<FormCreatorAppService> _logger;



    public FormCreatorAppService(IPlatformHooshvareResolver resolver,

        IHooshvareRuntimeAppService runtime, IFormDefinitionAppService forms,

        ILogger<FormCreatorAppService>? logger = null)

    {

        _resolver = resolver;

        _runtime = runtime;

        _forms = forms;

        _logger = logger ?? NullLogger<FormCreatorAppService>.Instance;

    }

    /// <summary>Hooshvare is optional. Hosts without it still construct this service.</summary>

    public FormCreatorAppService(IFormDefinitionAppService forms, IServiceProvider serviceProvider,

        ILogger<FormCreatorAppService>? logger = null)

    {

        _resolver = serviceProvider.GetService<IPlatformHooshvareResolver>();

        _runtime = serviceProvider.GetService<IHooshvareRuntimeAppService>();

        _forms = forms;

        _logger = logger ?? NullLogger<FormCreatorAppService>.Instance;

    }

    private void EnsureHooshvareAvailable()

    {

        if (_resolver is null || _runtime is null)

        {

            throw new BusinessException(SufiFormsErrorCodes.HooshvareUnavailable);

        }

    }



    public virtual async Task<FormCreatorReplyDto> ConverseAsync(FormCreatorConversationInput input)

    {

        await CheckOperationAsync(input.DefinitionId);

        EnsureHooshvareAvailable();

        if (input.AttachmentFileIds == null || input.AttachmentFileIds.Count > 10 ||

            input.History == null || input.History.Count > 60 ||

            input.History.Any(m => m == null || string.IsNullOrWhiteSpace(m.Content) || m.Content.Length > 32000 ||

                m.AttachmentFileIds == null || m.AttachmentFileIds.Count > 10))

            throw new BusinessException("SufiForms:CreatorConversationTooLong");

        var userLines = input.History.Where(message => !message.IsAssistant).Select(message => message.Content).ToList();

        var reviewFromHistory = input.PrepareProposal && string.IsNullOrWhiteSpace(input.Message);

        if (reviewFromHistory)

        {

            var missing = FormCreatorKeyFields.Missing(userLines);

            if (missing.Count > 0)

            {

                return new FormCreatorReplyDto

                {

                    Message = string.Join(", ", missing),

                    Missing = missing.ToList()

                };

            }

            input.Message = FormCreatorKeyFields.ReviewInstruction;

        }

        else if (string.IsNullOrWhiteSpace(input.Message) && input.AttachmentFileIds.Count == 0)

            throw new BusinessException("SufiForms:CreatorInvalidReply");

        var hooshvareId = await _resolver!.GetRuntimeIdByKeyAsync(SufiFormsHooshvareKeys.FormCreator);

        var conversation = await PrepareConversationAsync(input, hooshvareId);

        var result = await SendToRuntimeAsync(new HooshvareRuntimeRequestDto

        {

            HooshvareId = hooshvareId,
            ProgressTurnId = input.ProgressTurnId,
            SessionId = input.SessionId,

            Message = conversation.Message,

            MessageContentParts = conversation.MessageContentParts,

            ResponseSchema = CreateReplySchema(),

            ModelConfigurationId = input.ModelConfigurationId,

            PersistChatSession = true,

            ConversationHistory = conversation.ConversationHistory,

            MetadataJson = Context(input.DefinitionId, input.PrepareProposal ? "proposal" : "discovery", input.Proposal)

        });

        if (string.Equals(result.FinishReason, "length", StringComparison.OrdinalIgnoreCase))

        {

            var repaired = FormCreatorReplyRepair.TryRepair(result.Message);

            if (repaired != null)

            {

                return await FinishReplyAsync(input, repaired, reviewFromHistory, userLines);

            }

        }

        if (string.Equals(result.FinishReason, "length", StringComparison.OrdinalIgnoreCase) ||

            string.Equals(result.FinishReason, "content_filter", StringComparison.OrdinalIgnoreCase))

        {

            _logger.LogWarning("Form Creator reply did not complete. FinishReason={FinishReason}, ResponseLength={ResponseLength}",

                result.FinishReason, result.Message?.Length ?? 0);

            throw new BusinessException("SufiForms:CreatorInvalidReply");

        }

        var response = UnwrapReply(result.Message);

        FormCreatorReplyDto? reply;

        try

        {

            reply = JsonSerializer.Deserialize<FormCreatorReplyDto>(response,

                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        }

        catch (JsonException exception)

        {

            // Do not log the provider reply or exception text: either may contain user data.

            var repaired = FormCreatorReplyRepair.TryRepair(result.Message);

            if (repaired != null)

                return await FinishReplyAsync(input, repaired, reviewFromHistory, userLines);

            _logger.LogWarning(

                "Form Creator reply is not a valid JSON envelope. ResponseLength={ResponseLength}, Line={Line}, BytePosition={BytePosition}, FinishReason={FinishReason}",

                result.Message?.Length ?? 0, exception.LineNumber, exception.BytePositionInLine, result.FinishReason);

            throw new BusinessException("SufiForms:CreatorInvalidReply");

        }

        if (reply?.Proposal?.Length > FormCreatorReplyRepair.MaxFieldLength)

            reply.Proposal = reply.Proposal[..FormCreatorReplyRepair.MaxFieldLength];

        if (reply == null || string.IsNullOrWhiteSpace(reply.Message) ||

            reply.Message.Length > FormCreatorReplyRepair.MaxFieldLength ||

            IsExamplePlaceholder(reply.Message))

        {

            _logger.LogWarning(

                "Form Creator reply failed envelope validation. HasMessage={HasMessage}, MessageLength={MessageLength}, ProposalLength={ProposalLength}",

                !string.IsNullOrWhiteSpace(reply?.Message), reply?.Message?.Length ?? 0, reply?.Proposal?.Length ?? 0);

            throw new BusinessException("SufiForms:CreatorInvalidReply");

        }

        return await FinishReplyAsync(input, reply, reviewFromHistory, userLines);

    }

    private async Task<FormCreatorReplyDto> FinishReplyAsync(

        FormCreatorConversationInput input, FormCreatorReplyDto reply, bool reviewFromHistory, List<string> userLines)

    {

        if (reviewFromHistory && string.IsNullOrWhiteSpace(reply.Proposal))

        {

            reply.Proposal = FormCreatorKeyFields.Draft(userLines);

            reply.Missing = new List<string>();

        }

        if (!string.IsNullOrWhiteSpace(reply.Proposal))

            reply.Proposal = FormCreatorProposalSanitizer.SanitizeProposal(reply.Proposal);

        await RememberTurnAsync(input, reply);

        return reply;

    }



    private static SufiAIJsonResponseSchema CreateReplySchema() => new()

    {

        Name = "form_creator_reply",

        SchemaJson = """

            {

              "type": "object",

              "properties": {

                "message": { "type": "string" },

                "proposal": { "type": ["string", "null"] }

              },

              "required": ["message", "proposal"],

              "additionalProperties": false

            }

            """

    };



    private static string UnwrapReply(string? response)

    {

        var text = FormCreatorProposalSanitizer.SanitizeRaw(response);

        // Accept one complete Markdown JSON fence, never arbitrary prose, partial JSON,

        // or multiple objects. Proposal Markdown inside the JSON is left untouched.

        if (!text.StartsWith("```", StringComparison.Ordinal) ||

            !text.EndsWith("```", StringComparison.Ordinal)) return text;

        var newline = text.IndexOf('\n');

        if (newline < 0 || newline >= text.Length - 3) return text;

        var language = text.Substring(3, newline - 3).Trim();

        return language.Length == 0 || language.Equals("json", StringComparison.OrdinalIgnoreCase)

            ? text.Substring(newline + 1, text.Length - newline - 4).Trim()

            : text;

    }



    public virtual async Task<FormDefinitionDto> BuildAsync(FormCreatorBuildInput input)

    {

        if (!input.Confirmed || string.IsNullOrWhiteSpace(input.Proposal))

            throw new BusinessException("SufiForms:CreatorConfirmationRequired");

        await CheckOperationAsync(input.DefinitionId);

        EnsureHooshvareAvailable();

        using var scope = new FormCreatorBuildScope(input.DefinitionId);

        try

        {

            await SendToRuntimeAsync(new HooshvareRuntimeRequestDto

            {

                HooshvareId = await _resolver!.GetRuntimeIdByKeyAsync(SufiFormsHooshvareKeys.FormCreator),
                ProgressTurnId = input.ProgressTurnId,
                Message = "Build exactly the approved proposal using the definition tool. Do not add requirements or publish.",

                ModelConfigurationId = input.ModelConfigurationId,

                PersistChatSession = false,

                MetadataJson = Context(input.DefinitionId, "build", FormCreatorProposalSanitizer.SanitizeProposal(input.Proposal))

            });

        }

        catch (OperationCanceledException)

        {

            throw;

        }

        catch (Exception exception) when (scope.Definition != null)

        {

            // V247: the definition tool already returned a validated draft. The model's
            // closing reply is what hangs on "Working on your reply" and must not discard it.

            _logger.LogWarning(

                exception,

                "Form Creator closing reply failed after the definition tool staged a draft. Persisting the staged definition.");

        }

        var definition = scope.Definition ?? throw new BusinessException("SufiForms:CreatorNoDefinition");

        return input.DefinitionId.HasValue

            ? await _forms.UpdateAsync(input.DefinitionId.Value, definition)

            : await _forms.CreateAsync(definition);

    }



    protected virtual async Task CheckOperationAsync(Guid? id)

    {

        await AuthorizationService.CheckAsync(id.HasValue

            ? SufiFormsPermissions.Forms.Edit : SufiFormsPermissions.Forms.Create);

        if (id.HasValue && (await _forms.GetAsync(id.Value)).PublishState != FormPublishState.Draft)

            throw new BusinessException("SufiForms:CreatorDraftOnly");

    }



    private async Task<HooshvareRuntimeResultDto> SendToRuntimeAsync(HooshvareRuntimeRequestDto request)

    {

        using var timeout = new CancellationTokenSource(CreatorRuntimeTimeout);

        try

        {

            return await _runtime!.SendAsync(request, timeout.Token).WaitAsync(timeout.Token);

        }

        catch (Exception exception) when (exception is TimeoutException ||

            exception is OperationCanceledException { InnerException: TimeoutException } ||

            exception is OperationCanceledException && timeout.IsCancellationRequested)

        {

            throw new BusinessException("SufiForms:CreatorResponseTimedOut", innerException: exception);

        }

        catch (Exception exception) when (exception is HttpIOException ||

            exception is HttpRequestException { StatusCode: null })

        {

            // Never replay a tool-enabled turn or persist a staged definition after transport failure.

            throw new BusinessException("SufiForms:CreatorResponseInterrupted", innerException: exception);

        }

    }



    protected virtual TimeSpan CreatorRuntimeTimeout => TimeSpan.FromSeconds(60);

    private static bool IsExamplePlaceholder(string message) =>

        string.Equals(message.Trim(), "conversational reply", StringComparison.OrdinalIgnoreCase);

    private static string Context(Guid? id, string phase, string? proposal) =>

        HooshvareRequestContextMetadata.BuildJson(new Dictionary<string, string>

        {

            ["operation"] = id.HasValue ? "edit" : "create",

            ["definitionId"] = id?.ToString() ?? "(none)",

            ["phase"] = phase,

            ["proposal"] = string.IsNullOrWhiteSpace(proposal) ? "(none)" : proposal

        });

}

