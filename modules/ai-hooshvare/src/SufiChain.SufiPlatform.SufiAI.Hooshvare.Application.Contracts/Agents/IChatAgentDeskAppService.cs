using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public static class ChatAgentSessionStamp
{
    public const string AgentKey = "chatAgentKey";
}

public interface IChatAgentDeskAppService : IApplicationService
{
    Task<List<ChatAgentProfileDto>> GetMineAsync();

    Task<ChatAgentProfileDto> CreateAsync(CreateChatAgentInput input);

    Task<ChatAgentProfileDto> RenameAsync(Guid id, string name);

    Task<ChatAgentProfileDto> ReplaceInstructionsAsync(Guid id, string standingInstructions);

    Task PauseAsync(Guid id);

    Task DeleteAsync(Guid id);

    Task<List<ChatAgentSkillDto>> GetSkillsAsync(Guid? agentProfileId);

    Task<ChatAgentSkillDto> SaveSkillAsync(SaveChatAgentSkillInput input);

    Task<ChatAgentRoutineDto> SaveRoutineAsync(SaveChatAgentRoutineInput input);

    Task<ChatAgentRoutineDto> UpdateRoutineAsync(Guid id, UpdateChatAgentRoutineInput input);

    Task<List<ChatAgentRoutineDto>> GetRoutinesAsync(Guid? agentProfileId);

    Task<ChatAgentWorkspaceDto> GetWorkspaceAsync(Guid? agentProfileId);

    Task SetProjectAsync(Guid? agentProfileId, Guid? projectId);

    Task AttachCalendarAsync(Guid? agentProfileId, Guid calendarId);

    Task DetachCalendarAsync(Guid? agentProfileId, Guid calendarId);

    Task<List<ChatAgentChoiceDto>> SearchProjectsAsync(string? filter);

    Task<List<ChatAgentChoiceDto>> SearchCalendarsAsync(string? filter);

    Task PauseRoutineAsync(Guid id, string? subjectRef);

    Task<ChatAgentTurnResultDto> TestRoutineAsync(Guid id);
}

public class ChatAgentProfileDto
{
    public Guid? Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string StandingInstructions { get; set; } = string.Empty;

    public bool IsPaused { get; set; }

    public bool IsDefault { get; set; }
}

public class CreateChatAgentInput
{
    public string Name { get; set; } = string.Empty;

    public string StandingInstructions { get; set; } = string.Empty;
}

public class SaveChatAgentSkillInput
{
    public Guid? AgentProfileId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string WhenToUse { get; set; } = string.Empty;

    public string Steps { get; set; } = string.Empty;

    public string ApprovalActions { get; set; } = string.Empty;
}

public class ChatAgentSkillDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string WhenToUse { get; set; } = string.Empty;
}

public class SaveChatAgentRoutineInput
{
    public Guid? AgentProfileId { get; set; }

    public Guid SessionId { get; set; }

    public Guid? SkillId { get; set; }

    public string Instruction { get; set; } = string.Empty;

    public int? IntervalMinutes { get; set; }

    public int? DayOfWeek { get; set; }

    public int? Hour { get; set; }

    public int? Minute { get; set; }

    public string? TimeZoneId { get; set; }

    public string? EventName { get; set; }

    public string? SubjectRef { get; set; }

    public ChatAgentRepeatKind? RepeatKind { get; set; }

    public int? RepeatEvery { get; set; }
}

public class UpdateChatAgentRoutineInput
{
    public string Instruction { get; set; } = string.Empty;

    public int Hour { get; set; }

    public int Minute { get; set; }

    public ChatAgentRepeatKind RepeatKind { get; set; }

    public int? RepeatEvery { get; set; }

    public string? TimeZoneId { get; set; }
}

public class ChatAgentRoutineDto
{
    public Guid Id { get; set; }

    public string Instruction { get; set; } = string.Empty;

    public bool IsPaused { get; set; }

    public DateTime? NextRunAt { get; set; }

    public string? EventName { get; set; }

    public string? SubjectRef { get; set; }

    public int? Hour { get; set; }

    public int? Minute { get; set; }

    public string TimeZoneId { get; set; } = "UTC";

    public ChatAgentRepeatKind? RepeatKind { get; set; }

    public int? RepeatEvery { get; set; }
}

public class ChatAgentWorkspaceDto
{
    public Guid? HelpDeskProjectId { get; set; }

    public string? HelpDeskProjectName { get; set; }

    public string? HelpDeskProjectKey { get; set; }

    public List<ChatAgentCalendarLinkDto> Calendars { get; set; } = [];
}

public class ChatAgentCalendarLinkDto
{
    public Guid CalendarId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsDefault { get; set; }
}

public class ChatAgentChoiceDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Detail { get; set; }
}
