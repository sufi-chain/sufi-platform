using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Calendar.Availability;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using RequiresFeatureAttribute = SufiChain.SufiPlatform.Features.RequiresFeatureAttribute;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

[Authorize(ChatPermissions.Inbox.User)]
[Authorize(AIHooshvarePermissions.Agents)]
[RequiresFeature(SufiAiHooshvaresFeatures.Enable, SufiAiHooshvaresFeatures.Agents, RequiresAll = true)]
public class ChatAgentDeskAppService : SufiApplicationService, IChatAgentDeskAppService
{
    private readonly IRepository<ChatAgentProfile, Guid> _profiles;
    private readonly IRepository<ChatAgentSkill, Guid> _skills;
    private readonly IRepository<ChatAgentRoutine, Guid> _routines;
    private readonly IRepository<ChatAgentDeskBinding, Guid> _bindings;
    private readonly IRepository<ChatAgentCalendarLink, Guid> _calendars;
    private readonly IChatAgentOrchestratorAppService _orchestrator;
    private readonly IAvailabilityCalendarAppService _calendarApp;
    private readonly ICalendarCatalogIntegrationService _calendarCatalog;
    private readonly IHelpDeskProjectAppService _projects;

    public ChatAgentDeskAppService(
        IRepository<ChatAgentProfile, Guid> profiles,
        IRepository<ChatAgentSkill, Guid> skills,
        IRepository<ChatAgentRoutine, Guid> routines,
        IRepository<ChatAgentDeskBinding, Guid> bindings,
        IRepository<ChatAgentCalendarLink, Guid> calendars,
        IChatAgentOrchestratorAppService orchestrator,
        IAvailabilityCalendarAppService calendarApp,
        ICalendarCatalogIntegrationService calendarCatalog,
        IHelpDeskProjectAppService projects)
    {
        _profiles = profiles;
        _skills = skills;
        _routines = routines;
        _bindings = bindings;
        _calendars = calendars;
        _orchestrator = orchestrator;
        _calendarApp = calendarApp;
        _calendarCatalog = calendarCatalog;
        _projects = projects;
        LocalizationResource = typeof(AIHooshvareResource);
    }

    public virtual async Task<List<ChatAgentProfileDto>> GetMineAsync()
    {
        var ownerId = RequireUser();
        var mine = await _profiles.GetListAsync(profile => profile.OwnerUserId == ownerId);
        var result = new List<ChatAgentProfileDto>
        {
            new()
            {
                Key = ChatAgentDeskConsts.HomeKey,
                Name = L["Hooshvare:ChatAgent"],
                IsDefault = true
            }
        };
        result.AddRange(mine.OrderBy(profile => profile.Name).Select(ToDto));
        return result;
    }

    [SufiAiMcpTool(
        "agent.create",
        "Creates a private agent only when the person asked for a new agent. Do not call this while already talking as an agent. Instructions can narrow work. They cannot grant tools or permissions.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task<ChatAgentProfileDto> CreateAsync(CreateChatAgentInput input)
    {
        if (HooshvareToolSession.AgentProfileId is Guid
            && !ChatAgentBehavior.AsksToCreateAgent(HooshvareToolSession.UserText))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentAlreadyActive)
                .WithData("Reason", "Already this agent. Save the routine here instead of creating another agent.");
        }

        var ownerId = RequireUser();
        var key = await UniqueKeyAsync(ownerId, input.Name);
        var profile = new ChatAgentProfile(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            ownerId,
            input.Name,
            key,
            input.StandingInstructions ?? string.Empty);
        await _profiles.InsertAsync(profile, autoSave: true);
        await TryCreateDefaultCalendarAsync(profile);
        return ToDto(profile);
    }

    public virtual async Task<ChatAgentProfileDto> RenameAsync(Guid id, string name)
    {
        var profile = await GetOwnedAsync(id);
        profile.Rename(name);
        await _profiles.UpdateAsync(profile, autoSave: true);
        return ToDto(profile);
    }

    public virtual async Task<ChatAgentProfileDto> ReplaceInstructionsAsync(Guid id, string standingInstructions)
    {
        var profile = await GetOwnedAsync(id);
        profile.ReplaceInstructions(standingInstructions);
        await _profiles.UpdateAsync(profile, autoSave: true);
        return ToDto(profile);
    }

    public virtual async Task PauseAsync(Guid id)
    {
        var profile = await GetOwnedAsync(id);
        profile.Pause();
        await _profiles.UpdateAsync(profile, autoSave: true);
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var profile = await GetOwnedAsync(id);
        var skills = await _skills.GetListAsync(skill => skill.AgentProfileId == profile.Id);
        var routines = await _routines.GetListAsync(routine => routine.AgentProfileId == profile.Id);
        await _skills.DeleteManyAsync(skills, autoSave: true);
        await _routines.DeleteManyAsync(routines, autoSave: true);
        var links = await _calendars.GetListAsync(link => link.OwnerUserId == profile.OwnerUserId && link.AgentProfileId == profile.Id);
        var bindings = await _bindings.GetListAsync(binding => binding.OwnerUserId == profile.OwnerUserId && binding.AgentProfileId == profile.Id);
        await _calendars.DeleteManyAsync(links, autoSave: true);
        await _bindings.DeleteManyAsync(bindings, autoSave: true);
        await _profiles.DeleteAsync(profile, autoSave: true);
    }

    public virtual async Task<List<ChatAgentSkillDto>> GetSkillsAsync(Guid? agentProfileId)
    {
        var ownerId = RequireUser();
        var skills = await _skills.GetListAsync(skill =>
            skill.OwnerUserId == ownerId &&
            (agentProfileId == null
                ? skill.AgentProfileId == null
                : skill.AgentProfileId == null || skill.AgentProfileId == agentProfileId));
        return skills
            .OrderBy(skill => skill.Name)
            .Select(skill => new ChatAgentSkillDto
            {
                Id = skill.Id,
                Name = skill.Name,
                WhenToUse = skill.WhenToUse
            })
            .ToList();
    }

    [SufiAiMcpTool(
        "agent.read_skill",
        "Reads the steps of one skill listed for this turn. Pass the skill name. Call it when that skill matches the request.",
        Category = "Chat Agent",
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual async Task<string> ReadSkillAsync(string name)
    {
        var ownerId = RequireUser();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException(AIHooshvareErrorCodes.AgentSkillNameRequired);
        }

        var profileId = HooshvareToolSession.AgentProfileId;
        var skills = await _skills.GetListAsync(skill =>
            skill.OwnerUserId == ownerId &&
            (skill.AgentProfileId == null || skill.AgentProfileId == profileId));
        var skill = skills.FirstOrDefault(item =>
            string.Equals(item.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (skill == null)
        {
            return "This agent has no skill with that name.";
        }

        return skill.Steps;
    }

    [SufiAiMcpTool(
        "agent.save_skill",
        "Saves steps the user just did as a named skill. A skill can belong to one agent or to all of that user's agents.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task<ChatAgentSkillDto> SaveSkillAsync(SaveChatAgentSkillInput input)
    {
        var ownerId = RequireUser();
        if (input.AgentProfileId is Guid profileId)
        {
            await GetOwnedAsync(profileId);
        }

        var skill = new ChatAgentSkill(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            ownerId,
            input.AgentProfileId,
            input.Name,
            input.WhenToUse,
            input.Steps,
            input.ApprovalActions);
        await _skills.InsertAsync(skill, autoSave: true);
        return new ChatAgentSkillDto { Id = skill.Id, Name = skill.Name, WhenToUse = skill.WhenToUse };
    }

    [SufiAiMcpTool(
        "agent.save_routine",
        "Saves a routine on this agent. Call this in the same turn they ask for a reminder or a repeating routine. Instruction is the person's sentence. Hour and Minute are the clock they named. RepeatKind is optional: Minutes needs RepeatEvery of at least 15, Hours needs RepeatEvery of at least 1. Daily, Weekly, Monthly, and Yearly need no number. Do not call agent.create first. An event routine still waits for that event.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task<ChatAgentRoutineDto> SaveRoutineAsync(SaveChatAgentRoutineInput input)
    {
        CompleteRoutineInput(input);
        var ownerId = RequireUser();
        if (input.AgentProfileId is Guid profileId)
        {
            await GetOwnedAsync(profileId);
        }

        var routine = new ChatAgentRoutine(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            ownerId,
            input.AgentProfileId,
            input.SessionId,
            input.Instruction,
            input.TimeZoneId ?? "UTC");
        if (input.SkillId is Guid skillId)
        {
            var skill = await _skills.GetAsync(skillId);
            if (skill.OwnerUserId != ownerId)
            {
                throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
            }

            routine.AttachSkill(skillId);
        }

        ApplySchedule(routine, input);
        await _routines.InsertAsync(routine, autoSave: true);
        return ToDto(routine);
    }

    public virtual async Task<ChatAgentRoutineDto> UpdateRoutineAsync(Guid id, UpdateChatAgentRoutineInput input)
    {
        var ownerId = RequireUser();
        var routine = await _routines.GetAsync(id);
        if (routine.OwnerUserId != ownerId)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
        }

        routine.ReplaceInstruction(input.Instruction);
        routine.UseTimeZone(input.TimeZoneId);
        routine.SetRepeat(input.RepeatKind, input.Hour, input.Minute, input.RepeatEvery, Clock.Now);
        await _routines.UpdateAsync(routine, autoSave: true);
        return ToDto(routine);
    }

    public virtual async Task<List<ChatAgentRoutineDto>> GetRoutinesAsync(Guid? agentProfileId)
    {
        var ownerId = RequireUser();
        var routines = await _routines.GetListAsync(routine =>
            routine.OwnerUserId == ownerId && routine.AgentProfileId == agentProfileId);
        return routines.Select(ToDto).ToList();
    }

    [SufiAiMcpTool(
        "agent.pause_routine",
        "Pauses one routine. Pass subjectRef to pause only the reminder for that customer, job, or payment.",
        Category = "Chat Agent",
        Effect = AgentActionEffect.Write)]
    public virtual async Task PauseRoutineAsync(Guid id, string? subjectRef)
    {
        var ownerId = RequireUser();
        ChatAgentRoutine? routine = null;
        if (id != Guid.Empty)
        {
            routine = await _routines.FindAsync(id);
        }

        if (routine == null && !string.IsNullOrWhiteSpace(subjectRef))
        {
            var matches = await _routines.GetListAsync(item =>
                item.OwnerUserId == ownerId && item.SubjectRef == subjectRef && !item.IsPaused);
            routine = matches.FirstOrDefault();
        }

        if (routine == null || routine.OwnerUserId != ownerId)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
        }

        routine.Pause();
        await _routines.UpdateAsync(routine, autoSave: true);
    }

    public virtual async Task<ChatAgentTurnResultDto> TestRoutineAsync(Guid id)
    {
        var ownerId = RequireUser();
        var routine = await _routines.GetAsync(id);
        if (routine.OwnerUserId != ownerId)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
        }

        return await _orchestrator.HandleUserMessageAsync(new ChatAgentUserTurnInput
        {
            SessionId = routine.SessionId,
            UserMessageId = GuidGenerator.Create(),
            Text = routine.Instruction,
            AgentProfileId = routine.AgentProfileId,
            Culture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
        });
    }

    private static void CompleteRoutineInput(SaveChatAgentRoutineInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Instruction))
        {
            input.Instruction = (HooshvareToolSession.UserText ?? string.Empty).Trim();
        }

        if (input.SessionId == Guid.Empty && HooshvareToolSession.SessionId is Guid sessionId)
        {
            input.SessionId = sessionId;
        }

        if (input.AgentProfileId == null)
        {
            input.AgentProfileId = HooshvareToolSession.AgentProfileId;
        }

        if (input.Hour == null && ChatAgentBehavior.ClockFromText(input.Instruction) is { } clock)
        {
            input.Hour = clock.Hour;
            input.Minute ??= clock.Minute;
        }

        if (input.RepeatKind == null
            && input.IntervalMinutes == null
            && string.IsNullOrWhiteSpace(input.EventName)
            && input.Hour != null
            && ChatAgentBehavior.SaysDaily(input.Instruction))
        {
            input.RepeatKind = ChatAgentRepeatKind.Daily;
        }
    }

    private void ApplySchedule(ChatAgentRoutine routine, SaveChatAgentRoutineInput input)
    {
        var now = Clock.Now;
        if (!string.IsNullOrWhiteSpace(input.EventName))
        {
            routine.SetEvent(input.EventName, input.SubjectRef);
            return;
        }

        if (input.RepeatKind is ChatAgentRepeatKind kind)
        {
            if (input.Hour is not int repeatHour || input.Minute is not int repeatMinute)
            {
                throw new BusinessException(AIHooshvareErrorCodes.AgentScheduleIncomplete);
            }

            routine.SetRepeat(kind, repeatHour, repeatMinute, input.RepeatEvery, now);
            return;
        }

        if (input.IntervalMinutes is int minutes)
        {
            routine.SetInterval(minutes, now);
            return;
        }

        if (input.Hour is int hour && input.Minute is int minute)
        {
            routine.SetClock(input.DayOfWeek, hour, minute, now);
            return;
        }

        throw new BusinessException(AIHooshvareErrorCodes.AgentScheduleIncomplete);
    }

    private async Task<string> UniqueKeyAsync(Guid ownerId, string name)
    {
        var builder = new StringBuilder();
        foreach (var character in (name ?? string.Empty).Trim().ToLowerInvariant())
        {
            builder.Append(char.IsLetterOrDigit(character) ? character : '-');
        }

        var root = builder.ToString().Trim('-');
        if (string.IsNullOrWhiteSpace(root))
        {
            root = "agent";
        }

        var key = root;
        var suffix = 2;
        while (await _profiles.AnyAsync(profile => profile.OwnerUserId == ownerId && profile.Key == key))
        {
            key = root + "-" + suffix;
            suffix++;
        }

        return key.Length > ChatAgentDeskConsts.MaxKeyLength
            ? key[..ChatAgentDeskConsts.MaxKeyLength]
            : key;
    }

    private async Task<ChatAgentProfile> GetOwnedAsync(Guid id)
    {
        var profile = await _profiles.GetAsync(id);
        if (profile.OwnerUserId != RequireUser())
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
        }

        return profile;
    }

    private Guid RequireUser() =>
        CurrentUser.Id ?? throw new BusinessException(AIHooshvareErrorCodes.AgentUserRequired);

    private static ChatAgentProfileDto ToDto(ChatAgentProfile profile) => new()
    {
        Id = profile.Id,
        Key = profile.Key,
        Name = profile.Name,
        StandingInstructions = profile.StandingInstructions,
        IsPaused = profile.IsPaused
    };

    private static ChatAgentRoutineDto ToDto(ChatAgentRoutine routine) => new()
    {
        Id = routine.Id,
        Instruction = routine.Instruction,
        IsPaused = routine.IsPaused,
        NextRunAt = routine.NextRunAt,
        EventName = routine.EventName,
        SubjectRef = routine.SubjectRef,
        Hour = routine.Hour,
        Minute = routine.Minute,
        TimeZoneId = routine.TimeZoneId,
        RepeatKind = routine.RepeatKind is int kind ? (ChatAgentRepeatKind)kind : null,
        RepeatEvery = routine.RepeatEvery
    };

    public virtual async Task<ChatAgentWorkspaceDto> GetWorkspaceAsync(Guid? agentProfileId)
    {
        var ownerId = await OwnAgentAsync(agentProfileId);
        var binding = await FindBindingAsync(ownerId, agentProfileId);
        var links = await LinksAsync(ownerId, agentProfileId);
        var visible = await SafeCalendarsAsync(null);
        var names = visible.ToDictionary(item => item.Id, item => item.Name);
        var workspace = new ChatAgentWorkspaceDto
        {
            HelpDeskProjectId = binding?.HelpDeskProjectId,
            Calendars = links.Select(link => new ChatAgentCalendarLinkDto
            {
                CalendarId = link.CalendarId,
                Name = names.TryGetValue(link.CalendarId, out var name) ? name : string.Empty,
                IsDefault = link.IsDefault
            }).ToList()
        };
        if (binding?.HelpDeskProjectId is Guid projectId)
        {
            try
            {
                var project = await _projects.GetAsync(projectId);
                workspace.HelpDeskProjectName = project.Name;
                workspace.HelpDeskProjectKey = project.Key;
            }
            catch (Exception ex) when (ex is BusinessException or AbpAuthorizationException)
            {
                workspace.HelpDeskProjectName = null;
            }
        }

        return workspace;
    }

    public virtual async Task SetProjectAsync(Guid? agentProfileId, Guid? projectId)
    {
        var ownerId = await OwnAgentAsync(agentProfileId);
        if (projectId is Guid id)
        {
            await _projects.GetAsync(id);
        }

        var binding = await FindBindingAsync(ownerId, agentProfileId) ?? await InsertBindingAsync(ownerId, agentProfileId);
        binding.SetProject(projectId);
        await _bindings.UpdateAsync(binding, autoSave: true);
    }

    public virtual async Task AttachCalendarAsync(Guid? agentProfileId, Guid calendarId)
    {
        var ownerId = await OwnAgentAsync(agentProfileId);
        await EnsureVisibleCalendarAsync(calendarId);
        var links = await LinksAsync(ownerId, agentProfileId);
        if (links.Any(link => link.CalendarId == calendarId))
        {
            return;
        }

        await _calendars.InsertAsync(new ChatAgentCalendarLink(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            ownerId,
            agentProfileId,
            calendarId,
            isDefault: false), autoSave: true);
    }

    public virtual async Task DetachCalendarAsync(Guid? agentProfileId, Guid calendarId)
    {
        var ownerId = await OwnAgentAsync(agentProfileId);
        var links = await LinksAsync(ownerId, agentProfileId);
        var link = links.FirstOrDefault(item => item.CalendarId == calendarId);
        if (link == null)
        {
            return;
        }

        if (link.IsDefault)
        {
            throw new BusinessException(AIHooshvareErrorCodes.DefaultCalendarCannotDetach);
        }

        await _calendars.DeleteAsync(link, autoSave: true);
    }

    public virtual async Task<List<ChatAgentChoiceDto>> SearchProjectsAsync(string? filter)
    {
        RequireUser();
        try
        {
            var page = await _projects.GetListAsync(new GetHelpDeskProjectsInput
            {
                Keyword = filter,
                MaxResultCount = 20
            });
            return page.Items.Select(item => new ChatAgentChoiceDto
            {
                Id = item.Id,
                Name = item.Name,
                Detail = item.Key
            }).ToList();
        }
        catch (Exception ex) when (ex is BusinessException or AbpAuthorizationException)
        {
            return [];
        }
    }

    public virtual async Task<List<ChatAgentChoiceDto>> SearchCalendarsAsync(string? filter)
    {
        RequireUser();
        var calendars = await SafeCalendarsAsync(filter);
        return calendars.Select(item => new ChatAgentChoiceDto
        {
            Id = item.Id,
            Name = item.Name
        }).ToList();
    }

    private async Task TryCreateDefaultCalendarAsync(ChatAgentProfile profile)
    {
        try
        {
            var created = await _calendarApp.CreateAsync(new CreateUpdateCalendarDto
            {
                Name = profile.Name,
                Kind = CalendarKind.Personal,
                TimeZoneId = TimeZoneInfo.Utc.Id,
                OwnerUserId = profile.OwnerUserId,
                Color = CalendarConsts.DefaultColor
            });
            await _calendars.InsertAsync(new ChatAgentCalendarLink(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                profile.OwnerUserId,
                profile.Id,
                created.Id,
                isDefault: true), autoSave: true);
        }
        catch (Exception ex) when (ex is AbpAuthorizationException or BusinessException)
        {
        }
    }

    private async Task EnsureVisibleCalendarAsync(Guid calendarId)
    {
        var visible = await SafeCalendarsAsync(null);
        if (visible.All(item => item.Id != calendarId))
        {
            throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound);
        }
    }

    private async Task<List<CalendarLookupDto>> SafeCalendarsAsync(string? filter)
    {
        try
        {
            return await _calendarCatalog.GetVisibleCalendarsAsync(filter);
        }
        catch (Exception ex) when (ex is AbpAuthorizationException or BusinessException)
        {
            return [];
        }
    }

    private async Task<Guid> OwnAgentAsync(Guid? agentProfileId)
    {
        var ownerId = RequireUser();
        if (agentProfileId is Guid profileId)
        {
            await GetOwnedAsync(profileId);
        }

        return ownerId;
    }

    private async Task<ChatAgentDeskBinding?> FindBindingAsync(Guid ownerId, Guid? agentProfileId)
    {
        var matches = await _bindings.GetListAsync(binding =>
            binding.OwnerUserId == ownerId && binding.AgentProfileId == agentProfileId);
        return matches.FirstOrDefault();
    }

    private async Task<ChatAgentDeskBinding> InsertBindingAsync(Guid ownerId, Guid? agentProfileId)
    {
        var binding = new ChatAgentDeskBinding(GuidGenerator.Create(), CurrentTenant.Id, ownerId, agentProfileId);
        await _bindings.InsertAsync(binding, autoSave: true);
        return binding;
    }

    private async Task<List<ChatAgentCalendarLink>> LinksAsync(Guid ownerId, Guid? agentProfileId)
    {
        return await _calendars.GetListAsync(link =>
            link.OwnerUserId == ownerId && link.AgentProfileId == agentProfileId);
    }
}
