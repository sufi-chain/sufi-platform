using System.Linq;

using System.Text;

using System.Text.Json;

using Microsoft.Extensions.Logging;

using SufiChain.SufiPlatform.SufiAI;

using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public sealed class HooshvareRagPlannerRequest

{

    public required HooshvareRuntimeRequestDto Input { get; init; }



    public required string ChatWorkspaceName { get; init; }



    public Guid? ModelConfigurationId { get; init; }



    public string? PriorMemory { get; init; }

}



public sealed class HooshvareRagPlannerDecision

{

    public bool SearchKb { get; init; }



    public string? Query { get; init; }



    public string? Memory { get; init; }



    public bool Succeeded { get; init; }



    /// <summary>True when the model reply was not a usable plan. Retrieval should run a top-K search.</summary>

    public bool InvalidPlan { get; init; }

}



public interface IHooshvareRagSearchPlanner

{

    Task<HooshvareRagPlannerDecision> DecideAsync(

        HooshvareRagPlannerRequest request,

        CancellationToken cancellationToken = default);

}



public class HooshvareRagSearchPlanner : IHooshvareRagSearchPlanner, ITransientDependency

{

    private static readonly SufiAIJsonResponseSchema ResponseSchema = new()

    {

        Name = "hooshvare_rag_planner",

        SchemaJson = """

            {

              "type": "object",

              "properties": {

                "searchKb": { "type": "boolean" },

                "query": { "type": ["string", "null"] },

                "memory": { "type": "string" }

              },

              "required": ["searchKb", "query", "memory"],

              "additionalProperties": false

            }

            """

    };



    protected ISufiAIChatService ChatService { get; }



    protected ILogger<HooshvareRagSearchPlanner> Logger { get; }



    public HooshvareRagSearchPlanner(

        ISufiAIChatService chatService,

        ILogger<HooshvareRagSearchPlanner> logger)

    {

        ChatService = chatService;

        Logger = logger;

    }



    public virtual async Task<HooshvareRagPlannerDecision> DecideAsync(

        HooshvareRagPlannerRequest request,

        CancellationToken cancellationToken = default)

    {

        cancellationToken.ThrowIfCancellationRequested();

        try

        {

            if (!await ChatService.IsAvailableAsync(cancellationToken))

            {

                return Skip(request.PriorMemory);

            }



            var response = await ChatService.CompleteAsync(

                new SufiAIChatRequest

                {

                    WorkspaceName = request.ChatWorkspaceName,

                    ModelConfigurationId = request.ModelConfigurationId,

                    Temperature = 0,

                    ResponseSchema = ResponseSchema,

                    SystemPrompt =

                        "You are a retrieval planner for a product hooshvare. Decide whether this user turn needs a knowledge-base vector search. Search when the user asks for documented product, project, or policy facts that are not already in the working memory or recent conversation. Skip greetings, thanks, chit-chat, and follow-ups already covered by memory or history. Keep memory as compact working notes of the current topic, entities, and constraints. Do not copy knowledge-base passages. Reply with JSON only.",

                    Messages =

                    [

                        new SufiAIChatMessage

                        {

                            Role = SufiAIChatRoles.User,

                            Content = BuildUserContent(request)

                        }

                    ]

                },

                cancellationToken);



            if (!TryParse(response.Content, out var searchKb, out var query, out var memory))

            {

                Logger.LogWarning("Hooshvare RAG planner returned unparseable JSON; falling back to a top-K knowledge search.");

                return InvalidPlan(request.PriorMemory);

            }



            return new HooshvareRagPlannerDecision

            {

                SearchKb = searchKb,

                Query = string.IsNullOrWhiteSpace(query) ? null : query.Trim(),

                Memory = HooshvareRagRuntimeOptionsDefaults.CapSessionMemory(memory) ?? request.PriorMemory,

                Succeeded = true

            };

        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)

        {

            throw;

        }

        catch (Exception exception)

        {

            Logger.LogWarning(exception, "Hooshvare RAG planner failed; skipping knowledge search.");

            return Skip(request.PriorMemory);

        }

    }



    private static HooshvareRagPlannerDecision Skip(string? priorMemory) => new()

    {

        SearchKb = false,

        Memory = priorMemory,

        Succeeded = false

    };



    private static HooshvareRagPlannerDecision InvalidPlan(string? priorMemory) => new()

    {

        SearchKb = false,

        Memory = priorMemory,

        Succeeded = false,

        InvalidPlan = true

    };



    private static string BuildUserContent(HooshvareRagPlannerRequest request)

    {

        var builder = new StringBuilder();

        builder.Append("Prior memory:\n");

        builder.AppendLine(string.IsNullOrWhiteSpace(request.PriorMemory) ? "(none)" : request.PriorMemory.Trim());

        builder.AppendLine();

        builder.AppendLine("Recent conversation:");

        var history = request.Input.ConversationHistory ?? [];

        foreach (var message in history.TakeLast(6))

        {

            if (string.IsNullOrWhiteSpace(message.Content))

            {

                continue;

            }



            var role = string.IsNullOrWhiteSpace(message.Role) ? "user" : message.Role.Trim();

            var content = message.Content.Trim();

            if (content.Length > 500)

            {

                content = content[..500].TrimEnd();

            }



            builder.Append(role).Append(": ").AppendLine(content);

        }



        if (history.Count == 0)

        {

            builder.AppendLine("(none)");

        }



        builder.AppendLine();

        builder.Append("Current user message:\n");

        builder.Append(request.Input.Message ?? string.Empty);

        return builder.ToString();

    }



    internal static bool TryParse(string? content, out bool searchKb, out string? query, out string? memory)

    {

        searchKb = false;

        query = null;

        memory = null;

        var text = ExtractJsonObject(content);

        if (string.IsNullOrWhiteSpace(text))

        {

            return false;

        }



        try

        {

            using var document = JsonDocument.Parse(text, new JsonDocumentOptions

            {

                AllowTrailingCommas = true,

                CommentHandling = JsonCommentHandling.Skip

            });

            if (document.RootElement.ValueKind != JsonValueKind.Object)

            {

                return false;

            }



            if (!TryReadSearchFlag(document.RootElement, out searchKb))

            {

                return false;

            }



            query = TryReadString(document.RootElement, "query", "searchQuery", "search_query");

            memory = TryReadString(document.RootElement, "memory", "sessionMemory", "session_memory");

            return true;

        }

        catch (JsonException)

        {

            return false;

        }

    }



    private static bool TryReadSearchFlag(JsonElement root, out bool searchKb)

    {

        searchKb = false;

        foreach (var name in new[] { "searchKb", "search_kb", "shouldSearch", "should_search" })

        {

            if (!TryGetPropertyIgnoreCase(root, name, out var element))

            {

                continue;

            }



            if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)

            {

                searchKb = element.GetBoolean();

                return true;

            }



            if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var number) && number is 0 or 1)

            {

                searchKb = number == 1;

                return true;

            }



            if (element.ValueKind == JsonValueKind.String && TryReadBooleanText(element.GetString(), out searchKb))

            {

                return true;

            }

        }



        return false;

    }



    private static bool TryReadBooleanText(string? text, out bool value)

    {

        value = false;

        if (string.IsNullOrWhiteSpace(text))

        {

            return false;

        }



        switch (text.Trim().ToLowerInvariant())

        {

            case "true":

            case "yes":

            case "1":

                value = true;

                return true;

            case "false":

            case "no":

            case "0":

                value = false;

                return true;

            default:

                return false;

        }

    }



    private static string? TryReadString(JsonElement root, params string[] names)

    {

        foreach (var name in names)

        {

            if (!TryGetPropertyIgnoreCase(root, name, out var element))

            {

                continue;

            }



            if (element.ValueKind == JsonValueKind.String)

            {

                return element.GetString();

            }



            if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)

            {

                return null;

            }

        }



        return null;

    }



    private static bool TryGetPropertyIgnoreCase(JsonElement root, string name, out JsonElement element)

    {

        foreach (var property in root.EnumerateObject())

        {

            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))

            {

                element = property.Value;

                return true;

            }

        }



        element = default;

        return false;

    }



    private static string ExtractJsonObject(string? response)

    {

        var text = UnwrapJson(response);

        if (string.IsNullOrWhiteSpace(text))

        {

            return string.Empty;

        }



        var start = text.IndexOf('{');

        var end = text.LastIndexOf('}');

        if (start >= 0 && end > start)

        {

            return text.Substring(start, end - start + 1);

        }



        return text.Trim();

    }



    private static string UnwrapJson(string? response)

    {

        var text = (response ?? string.Empty).Trim().TrimStart('\uFEFF');

        if (!text.Contains("```", StringComparison.Ordinal))

        {

            return text;

        }



        var fence = text.IndexOf("```", StringComparison.Ordinal);

        var close = text.LastIndexOf("```", StringComparison.Ordinal);

        if (close <= fence)

        {

            return text;

        }



        var body = text.Substring(fence + 3, close - fence - 3);

        var newline = body.IndexOf('\n');

        if (newline >= 0)

        {

            var language = body[..newline].Trim();

            if (language.Length == 0 || language.Equals("json", StringComparison.OrdinalIgnoreCase))

            {

                body = body[(newline + 1)..];

            }

        }



        return body.Trim();

    }


}

