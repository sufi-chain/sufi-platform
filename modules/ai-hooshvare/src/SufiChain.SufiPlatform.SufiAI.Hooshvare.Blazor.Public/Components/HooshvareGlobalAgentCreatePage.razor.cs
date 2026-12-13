using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.UI.Layout;
using Volo.Abp.Data;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class HooshvareGlobalAgentCreatePage
{
    private bool _creating;
    private int _step;
    private string _name = string.Empty;
    private string? _nameError;
    private string _instructions = string.Empty;
    private string? _createError;
    private bool _projectsEmpty;
    private bool _calendarsEmpty;
    private ChatAgentChoiceDto? _project;
    private ChatAgentChoiceDto? _extraCalendar;
    private readonly List<ChatAgentChoiceDto> _extraCalendars = [];
    private string _routineInstruction = string.Empty;
    private TimeOnly? _routineTime = new TimeOnly(9, 0);
    private ChatAgentRepeatKind _repeat = ChatAgentRepeatKind.None;
    private string _repeatEvery = "15";

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Hooshvare:AgentCreate"].Value;
        PageTrail.SetTail(
            new BreadcrumbItem(L["Hooshvare:AgentList"].Value, GlobalAiLauncherPolicy.FullPageRoute),
            new BreadcrumbItem(PageLayout.Title));
    }

    private Task ChangeStepAsync(int next)
    {
        if (next > _step && !HasName())
        {
            _nameError = L["Hooshvare:AgentNameRequired"].Value;
            return Task.CompletedTask;
        }

        _nameError = null;
        _step = next;
        return Task.CompletedTask;
    }

    private bool HasName() => !string.IsNullOrWhiteSpace(_name);

    private async Task CreateAsync()
    {
        if (_creating)
        {
            return;
        }

        if (!HasName())
        {
            _nameError = L["Hooshvare:AgentNameRequired"].Value;
            _step = 0;
            return;
        }

        _creating = true;
        _createError = null;
        try
        {
            var created = await Desk.CreateAsync(new CreateChatAgentInput
            {
                Name = _name.Trim(),
                StandingInstructions = _instructions
            });
            if (_project != null)
            {
                await Desk.SetProjectAsync(created.Id, _project.Id);
            }

            foreach (var calendar in _extraCalendars)
            {
                await Desk.AttachCalendarAsync(created.Id, calendar.Id);
            }

            if (!string.IsNullOrWhiteSpace(_routineInstruction) && _routineTime is TimeOnly time && created.Key is string key)
            {
                if (_repeat == ChatAgentRepeatKind.Minutes && (!int.TryParse(_repeatEvery, out var minutes) || minutes < ChatAgentRepeatRules.MinimumMinutes))
                {
                    _createError = L["Hooshvare:AgentRepeatMinimum"].Value;
                    return;
                }

                if (_repeat == ChatAgentRepeatKind.Hours && (!int.TryParse(_repeatEvery, out var hours) || hours < ChatAgentRepeatRules.MinimumHours))
                {
                    _createError = L["Hooshvare:AgentRepeatMinimum"].Value;
                    return;
                }

                var session = await Sessions.CreateAsync(new CreateChatSessionInput
                {
                    AccessMode = AccessMode.Internal,
                    ConversationKind = ConversationKind.Assistant,
                    ChannelOrigin = ChannelOrigin.Admin,
                    ExternalOrchestration = true,
                    Origin = ChatSessionOrigin.Contextual,
                    ExtraProperties = new ExtraPropertyDictionary
                    {
                        [ChatAgentSessionStamp.AgentKey] = key
                    }
                });
                int? every = int.TryParse(_repeatEvery, out var parsed) ? parsed : null;
                await Desk.SaveRoutineAsync(new SaveChatAgentRoutineInput
                {
                    AgentProfileId = created.Id,
                    SessionId = session.Id,
                    Instruction = _routineInstruction.Trim(),
                    Hour = time.Hour,
                    Minute = time.Minute,
                    RepeatKind = _repeat,
                    RepeatEvery = every,
                    TimeZoneId = TimeZoneInfo.Local.Id
                });
            }

            Navigation.NavigateTo($"{GlobalAiLauncherPolicy.FullPageRoute}/{created.Key}");
        }
        catch (Exception)
        {
            _createError = L["Hooshvare:AgentDeskSaveFailed"].Value;
        }
        finally
        {
            _creating = false;
        }
    }

    private async Task<IEnumerable<ChatAgentChoiceDto>> SearchProjectsAsync(string text)
    {
        var items = (await Desk.SearchProjectsAsync(text)).ToList();
        _projectsEmpty = items.Count == 0;
        return items;
    }

    private async Task<IEnumerable<ChatAgentChoiceDto>> SearchCalendarsAsync(string text)
    {
        var items = (await Desk.SearchCalendarsAsync(text)).ToList();
        _calendarsEmpty = items.Count == 0;
        return items;
    }

    private Task AddCalendarAsync(ChatAgentChoiceDto? calendar)
    {
        if (calendar != null && _extraCalendars.All(item => item.Id != calendar.Id))
        {
            _extraCalendars.Add(calendar);
        }

        _extraCalendar = null;
        return Task.CompletedTask;
    }
}
