using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalAgentPage
{
    [Parameter] public string AgentKey { get; set; } = "home";

    private GlobalAiAgentChoice? _agent;
    private Guid? _profileId;
    private string _title = string.Empty;
    private string _path = "/";
    private bool _loading = true;
    private string _section = "project";
    private string? _deskError;
    private ChatAgentWorkspaceDto _workspace = new();
    private readonly List<ChatAgentRoutineDto> _routines = [];
    private readonly List<AgentMemoryHitDto> _memory = [];
    private IReadOnlyList<ChatContextRailItem> _rail = [];

    private string SectionTitle => _section switch
    {
        "calendar" => L["Hooshvare:AgentCalendar"],
        "routine" => L["Hooshvare:AgentRoutine"],
        "memory" => L["Hooshvare:AgentMemory"],
        _ => L["Hooshvare:AgentProject"]
    };

    protected override async Task OnParametersSetAsync()
    {
        _loading = true;
        _agent = null;
        _profileId = null;
        _routines.Clear();
        _memory.Clear();
        _workspace = new ChatAgentWorkspaceDto();
        _rail =
        [
            new("project", "folder", L["Hooshvare:AgentProject"]),
            new("calendar", "calendar", L["Hooshvare:AgentCalendar"]),
            new("routine", "clock", L["Hooshvare:AgentRoutine"]),
            new("memory", "brain", L["Hooshvare:AgentMemory"])
        ];
        _path = GlobalAiLauncherPolicy.Normalize(Navigation.ToBaseRelativePath(Navigation.Uri));
        try
        {
            var agentsEnabled = await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents);
            var inbox = await IsGrantedAsync(ChatPermissions.Inbox.User);
            var agents = await IsGrantedAsync(AIHooshvarePermissions.Agents);
            if (!GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled, inbox, agents))
            {
                return;
            }

            if (string.Equals(AgentKey, "home", StringComparison.OrdinalIgnoreCase))
            {
                _title = L["Hooshvare:ChatAgent"].Value;
                _agent = GlobalAiAgentChoice.ForDesk(AgentKey, _title);
                PublishTrail(recordName: null);
                await LoadDeskAsync();
                return;
            }

            var mine = await Desk.GetMineAsync();
            var profile = mine.FirstOrDefault(item => string.Equals(item.Key, AgentKey, StringComparison.OrdinalIgnoreCase));
            if (profile?.Id is Guid profileId)
            {
                _title = profile.Name;
                _agent = GlobalAiAgentChoice.ForDesk(AgentKey, _title);
                _profileId = profileId;
                PublishTrail(profile.Name);
                await LoadDeskAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Agent page {AgentKey} could not be opened.", AgentKey);
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task LoadDeskAsync()
    {
        try
        {
            _workspace = await Desk.GetWorkspaceAsync(_profileId);
            _routines.AddRange(await Desk.GetRoutinesAsync(_profileId));
            if (CurrentUser.Id is Guid userId)
            {
                var hits = await Memory.RetrieveAsync(
                    AgentMemorySubjectKinds.ChatAgent,
                    AgentMemorySubjectKinds.DeskSubjectId(userId, AgentKey),
                    exactKey: null);
                _memory.AddRange(hits);
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Agent desk for {AgentKey} could not be loaded.", AgentKey);
            _deskError = L["Hooshvare:AgentDeskSaveFailed"];
        }
    }

    private async Task ForgetNoteAsync(AgentMemoryHitDto note)
    {
        try
        {
            await Memory.ForgetFactAsync(note.Id);
            _memory.RemoveAll(item => item.Id == note.Id);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Agent memory {MemoryId} was not erased.", note.Id);
            _deskError = L["Hooshvare:AgentDeskSaveFailed"];
        }
    }

    private void OpenEdit() =>
        Navigation.NavigateTo($"{GlobalAiLauncherPolicy.FullPageRoute}/{AgentKey}/edit?section={_section}");

    private string RoutineWhen(ChatAgentRoutineDto routine)
    {
        if (routine.Hour is not int hour || routine.Minute is not int minute)
        {
            return routine.EventName ?? string.Empty;
        }

        var clock = $"{hour:00}:{minute:00}";
        var repeat = routine.RepeatKind switch
        {
            ChatAgentRepeatKind.Minutes => L["Hooshvare:AgentRepeatMinutes"] + " " + routine.RepeatEvery,
            ChatAgentRepeatKind.Hours => L["Hooshvare:AgentRepeatHours"] + " " + routine.RepeatEvery,
            ChatAgentRepeatKind.Daily => L["Hooshvare:AgentRepeatDaily"].Value,
            ChatAgentRepeatKind.Weekly => L["Hooshvare:AgentRepeatWeekly"].Value,
            ChatAgentRepeatKind.Monthly => L["Hooshvare:AgentRepeatMonthly"].Value,
            ChatAgentRepeatKind.Yearly => L["Hooshvare:AgentRepeatYearly"].Value,
            ChatAgentRepeatKind.None => L["Hooshvare:AgentRepeatNone"].Value,
            _ => string.Empty
        };
        return string.IsNullOrWhiteSpace(repeat) ? clock : clock + " · " + repeat;
    }

    private void PublishTrail(string? recordName)
    {
        PageLayout.Title = string.IsNullOrWhiteSpace(recordName)
            ? (string.IsNullOrWhiteSpace(_title) ? L["Hooshvare:ChatAgent"].Value : _title)
            : recordName;
        PageTrail.SetTail(
            new BreadcrumbItem(L["Hooshvare:AgentList"].Value, GlobalAiLauncherPolicy.FullPageRoute),
            new BreadcrumbItem(PageLayout.Title));
    }
}
