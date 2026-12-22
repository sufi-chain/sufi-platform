using System.Collections;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// The project and calendars a desk turn may use. The orchestrator sets it for the turn.
/// </summary>
public static class ChatAgentDeskScope
{
    private static readonly AsyncLocal<State?> Current = new();

    public static bool IsActive => Current.Value != null;

    public static Guid? ProjectId => Current.Value?.ProjectId;

    public static void Begin(Guid? projectId, IEnumerable<Guid> calendarIds)
    {
        Current.Value = new State(projectId, calendarIds.ToHashSet());
    }

    public static void Clear() => Current.Value = null;

    public static void Enforce(string? toolName, IDictionary<string, object?>? arguments)
    {
        var state = Current.Value;
        if (state == null || string.IsNullOrWhiteSpace(toolName) || arguments == null)
        {
            return;
        }

        if (IsProjectTool(toolName))
        {
            if (state.ProjectId is not Guid bound)
            {
                return;
            }

            var requested = ReadProject(arguments);
            if (requested is Guid other && other != bound)
            {
                throw new BusinessException(AIHooshvareErrorCodes.AgentProjectOutOfScope)
                    .WithData("ProjectId", other);
            }

            WriteProject(arguments, bound);
        }

        if (!IsCalendarEventTool(toolName))
        {
            return;
        }

        var calendarId = ReadGuid(arguments, "calendarId");
        if (calendarId is Guid id)
        {
            if (!state.CalendarIds.Contains(id))
            {
                throw new BusinessException(AIHooshvareErrorCodes.AgentCalendarOutOfScope)
                    .WithData("CalendarId", id);
            }

            return;
        }

        if (toolName.Equals("calendar.create_event", StringComparison.OrdinalIgnoreCase) && state.CalendarIds.Count == 1)
        {
            arguments["calendarId"] = state.CalendarIds.First();
        }
    }

    private static bool IsProjectTool(string toolName) =>
        toolName.Equals("helpdesk.create_ticket", StringComparison.OrdinalIgnoreCase)
        || toolName.StartsWith("helpdesk.ticketing.board.", StringComparison.OrdinalIgnoreCase);

    private static bool IsCalendarEventTool(string toolName) =>
        toolName.Equals("calendar.create_event", StringComparison.OrdinalIgnoreCase)
        || toolName.Equals("calendar.move_event", StringComparison.OrdinalIgnoreCase)
        || toolName.Equals("calendar.cancel_event", StringComparison.OrdinalIgnoreCase)
        || toolName.Equals("calendar.move_occurrence", StringComparison.OrdinalIgnoreCase)
        || toolName.Equals("calendar.cancel_occurrence", StringComparison.OrdinalIgnoreCase);

    private static Guid? ReadProject(IDictionary<string, object?> arguments)
    {
        var direct = ReadGuid(arguments, "projectId");
        if (direct != null)
        {
            return direct;
        }

        if (arguments.TryGetValue("input", out var input) && input != null)
        {
            var property = input.GetType().GetProperty("ProjectId");
            if (property?.GetValue(input) is Guid id)
            {
                return id;
            }
        }

        return null;
    }

    private static void WriteProject(IDictionary<string, object?> arguments, Guid projectId)
    {
        if (arguments.ContainsKey("projectId") || arguments.Keys.Any(key => key.Equals("projectId", StringComparison.OrdinalIgnoreCase)))
        {
            var key = arguments.Keys.First(item => item.Equals("projectId", StringComparison.OrdinalIgnoreCase));
            arguments[key] = projectId;
        }
        else if (arguments.TryGetValue("input", out var input) && input != null)
        {
            input.GetType().GetProperty("ProjectId")?.SetValue(input, projectId);
        }
        else
        {
            arguments["projectId"] = projectId;
        }
    }

    private static Guid? ReadGuid(IDictionary<string, object?> arguments, string name)
    {
        var pair = arguments.FirstOrDefault(item => item.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
        return pair.Value switch
        {
            Guid id => id,
            string text when Guid.TryParse(text, out var parsed) => parsed,
            _ => null
        };
    }

    private sealed class State
    {
        public State(Guid? projectId, HashSet<Guid> calendarIds)
        {
            ProjectId = projectId;
            CalendarIds = calendarIds;
        }

        public Guid? ProjectId { get; }

        public HashSet<Guid> CalendarIds { get; }
    }
}
