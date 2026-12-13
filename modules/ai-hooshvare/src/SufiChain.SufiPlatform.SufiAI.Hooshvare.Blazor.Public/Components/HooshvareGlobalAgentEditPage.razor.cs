using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalAgentEditPage
{
    [Parameter] public string AgentKey { get; set; } = "home";

    private string _section = "project";
    private Guid? _profileId;
    private bool _saving;
    private string? _error;
    private ChatAgentWorkspaceDto _workspace = new();
    private readonly List<ChatAgentRoutineDto> _routines = [];
    private readonly List<AgentMemoryHitDto> _memory = [];
    private ChatAgentChoiceDto? _project;
    private ChatAgentChoiceDto? _calendar;
    private Guid? _editingRoutineId;
    private string _instruction = string.Empty;
    private TimeOnly? _time = new TimeOnly(9, 0);
    private ChatAgentRepeatKind _repeat = ChatAgentRepeatKind.Daily;
    private string _every = "15";
    private string _note = string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        var query = QueryHelpers.ParseQuery(new Uri(Navigation.Uri).Query);
        var section = query.TryGetValue("section", out var values) ? values.ToString() : null;
        if (section is "project" or "calendar" or "routine" or "memory")
        {
            _section = section;
        }

        var mine = await Desk.GetMineAsync();
        var profile = mine.FirstOrDefault(item => string.Equals(item.Key, AgentKey, StringComparison.OrdinalIgnoreCase));
        _profileId = string.Equals(AgentKey, "home", StringComparison.OrdinalIgnoreCase)
            ? null
            : profile?.Id;
        if (_profileId == null && !string.Equals(AgentKey, "home", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _workspace = await Desk.GetWorkspaceAsync(_profileId);
        _routines.Clear();
        _routines.AddRange(await Desk.GetRoutinesAsync(_profileId));
        _memory.Clear();
        if (CurrentUser.Id is Guid userId)
        {
            var hits = await Memory.RetrieveAsync(
                AgentMemorySubjectKinds.ChatAgent,
                AgentMemorySubjectKinds.DeskSubjectId(userId, AgentKey),
                exactKey: null);
            _memory.AddRange(hits);
        }

        if (_workspace.HelpDeskProjectId is Guid projectId)
        {
            _project = new ChatAgentChoiceDto
            {
                Id = projectId,
                Name = _workspace.HelpDeskProjectName ?? string.Empty
            };
        }
    }

    private async Task<IEnumerable<ChatAgentChoiceDto>> SearchProjectsAsync(string text) =>
        await Desk.SearchProjectsAsync(text);

    private async Task<IEnumerable<ChatAgentChoiceDto>> SearchCalendarsAsync(string text) =>
        await Desk.SearchCalendarsAsync(text);

    private Task SaveProjectAsync() => RunAsync(async () =>
    {
        await Desk.SetProjectAsync(_profileId, _project?.Id);
        await ReloadAsync();
    });

    private Task ClearProjectAsync() => RunAsync(async () =>
    {
        _project = null;
        await Desk.SetProjectAsync(_profileId, null);
        await ReloadAsync();
    });

    private Task AttachAsync(ChatAgentChoiceDto? calendar) => RunAsync(async () =>
    {
        if (calendar == null)
        {
            return;
        }

        await Desk.AttachCalendarAsync(_profileId, calendar.Id);
        _calendar = null;
        await ReloadAsync();
    });

    private Task DetachAsync(Guid calendarId) => RunAsync(async () =>
    {
        await Desk.DetachCalendarAsync(_profileId, calendarId);
        await ReloadAsync();
    });

    private void EditRoutine(ChatAgentRoutineDto routine)
    {
        _editingRoutineId = routine.Id;
        _instruction = routine.Instruction;
        if (routine.Hour is int hour && routine.Minute is int minute)
        {
            _time = new TimeOnly(hour, minute);
        }

        _repeat = routine.RepeatKind ?? ChatAgentRepeatKind.Daily;
        _every = routine.RepeatEvery?.ToString() ?? "15";
    }

    private Task PauseAsync(ChatAgentRoutineDto routine) => RunAsync(async () =>
    {
        await Desk.PauseRoutineAsync(routine.Id, null);
        await ReloadAsync();
    });

    private Task SaveRoutineAsync() => RunAsync(async () =>
    {
        if (_time is not TimeOnly time || string.IsNullOrWhiteSpace(_instruction))
        {
            _error = L["Hooshvare:AgentDeskSaveFailed"];
            return;
        }

        if (_repeat == ChatAgentRepeatKind.Minutes && (!int.TryParse(_every, out var minutes) || minutes < ChatAgentRepeatRules.MinimumMinutes))
        {
            _error = L["Hooshvare:AgentRepeatMinimum"];
            return;
        }

        int? every = int.TryParse(_every, out var parsed) ? parsed : null;
        if (_editingRoutineId is Guid routineId)
        {
            await Desk.UpdateRoutineAsync(routineId, new UpdateChatAgentRoutineInput
            {
                Instruction = _instruction.Trim(),
                Hour = time.Hour,
                Minute = time.Minute,
                RepeatKind = _repeat,
                RepeatEvery = every,
                TimeZoneId = TimeZoneInfo.Local.Id
            });
        }
        else
        {
            var session = await Sessions.CreateAsync(new CreateChatSessionInput
            {
                AccessMode = AccessMode.Internal,
                ConversationKind = ConversationKind.Assistant,
                ChannelOrigin = ChannelOrigin.Admin,
                ExternalOrchestration = true,
                Origin = ChatSessionOrigin.Contextual,
                ExtraProperties = new ExtraPropertyDictionary
                {
                    [ChatAgentSessionStamp.AgentKey] = AgentKey
                }
            });
            await Desk.SaveRoutineAsync(new SaveChatAgentRoutineInput
            {
                AgentProfileId = _profileId,
                SessionId = session.Id,
                Instruction = _instruction.Trim(),
                Hour = time.Hour,
                Minute = time.Minute,
                RepeatKind = _repeat,
                RepeatEvery = every,
                TimeZoneId = TimeZoneInfo.Local.Id
            });
        }

        _editingRoutineId = null;
        _instruction = string.Empty;
        await ReloadAsync();
    });

    private Task SaveNoteAsync(AgentMemoryHitDto note) => RunAsync(() => Memory.UpdateFactAsync(note.Id, note.Text));

    private Task AddNoteAsync() => RunAsync(async () =>
    {
        if (CurrentUser.Id is not Guid userId || string.IsNullOrWhiteSpace(_note))
        {
            return;
        }

        await Memory.RecordFactAsync(new RecordAgentMemoryFactInput
        {
            SubjectKind = AgentMemorySubjectKinds.ChatAgent,
            SubjectId = AgentMemorySubjectKinds.DeskSubjectId(userId, AgentKey),
            Key = "desk-" + Guid.NewGuid().ToString("N")[..8],
            Value = _note.Trim(),
            Provenance = "desk",
            Confidence = 1
        });
        _note = string.Empty;
        await ReloadAsync();
    });

    private async Task RunAsync(Func<Task> action)
    {
        _saving = true;
        _error = null;
        try
        {
            await action();
        }
        catch (Exception)
        {
            _error = L["Hooshvare:AgentDeskSaveFailed"];
        }
        finally
        {
            _saving = false;
        }
    }
}
