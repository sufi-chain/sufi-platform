using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;

/// <summary>
/// Development-only sample board, tickets, work logs, and one budget row for the user-guide project.
/// </summary>
public class HelpDeskSketchSampleSeed : ITransientDependency
{
    public const string ProjectName = "راهنمای کاربری سکو صوفی";

    private static readonly Sample[] Samples =
    [
        new("ورود به پنل مدیریت", TicketPriority.High, TicketWorkflowStatusKeys.New, false),
        new("تغییر زبان رابط", TicketPriority.Normal, TicketWorkflowStatusKeys.New, false),
        new("بارگذاری تصویر راهنما", TicketPriority.Urgent, TicketWorkflowStatusKeys.InProgress, true),
        new("جستجوی مقاله", TicketPriority.Normal, TicketWorkflowStatusKeys.InProgress, true),
        new("دسترسی نقش پشتیبان", TicketPriority.High, TicketWorkflowStatusKeys.InProgress, true),
        new("خروجی PDF راهنما", TicketPriority.Low, TicketWorkflowStatusKeys.Resolved, false),
        new("لینک منوی مدیریت خدمات و گردش کار", TicketPriority.Normal, TicketWorkflowStatusKeys.Resolved, true),
        new("به‌روزرسانی فهرست", TicketPriority.Critical, TicketWorkflowStatusKeys.New, false)
    ];

    private readonly IHelpDeskProjectRepository _projects;
    private readonly ITicketRepository _tickets;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly ITicketBoardRepository _boards;
    private readonly IRepository<TicketWorkLog, Guid> _workLogs;
    private readonly IRepository<ProjectBudget, Guid> _budgets;
    private readonly TicketManager _ticketManager;
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityUserRepository _users;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _currentTenant;

    public HelpDeskSketchSampleSeed(
        IHelpDeskProjectRepository projects,
        ITicketRepository tickets,
        ITicketWorkflowRepository workflows,
        ITicketBoardRepository boards,
        IRepository<TicketWorkLog, Guid> workLogs,
        IRepository<ProjectBudget, Guid> budgets,
        TicketManager ticketManager,
        IdentityUserManager userManager,
        IIdentityUserRepository users,
        IGuidGenerator guids,
        ICurrentTenant currentTenant)
    {
        _projects = projects;
        _tickets = tickets;
        _workflows = workflows;
        _boards = boards;
        _workLogs = workLogs;
        _budgets = budgets;
        _ticketManager = ticketManager;
        _userManager = userManager;
        _users = users;
        _guids = guids;
        _currentTenant = currentTenant;
    }

    public static bool IsDevelopmentHost()
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        return string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);
    }

    public virtual async Task EnsureAsync(CancellationToken cancellationToken = default)
    {
        if (!IsDevelopmentHost())
        {
            return;
        }

        var projects = await _projects.GetListAsync(cancellationToken: cancellationToken);
        var project = projects.FirstOrDefault(item => item.Name == ProjectName);
        if (project == null)
        {
            return;
        }

        var subjects = Samples.Select(sample => sample.Subject).ToList();
        var existing = await _tickets.GetListAsync(
            ticket => ticket.ProjectId == project.Id && subjects.Contains(ticket.Subject),
            cancellationToken: cancellationToken);
        if (existing.Count > 0)
        {
            return;
        }

        var workflow = await _workflows.FindDefaultForProjectAsync(project.Id, cancellationToken);
        if (workflow == null)
        {
            return;
        }

        var lanes = ResolveLanes(workflow);
        if (lanes.New == null || lanes.Doing == null || lanes.Done == null)
        {
            return;
        }

        await EnsureBoardAsync(project.Id, lanes, cancellationToken);
        var admin = await _users.FindByNormalizedUserNameAsync(_userManager.NormalizeName("admin"));
        Ticket? workLogTicket = null;
        foreach (var sample in Samples)
        {
            var ticket = await _ticketManager.CreateAsync(
                sample.Subject,
                sample.Subject,
                sample.Priority,
                admin?.Id,
                requesterContact: null,
                project.Id,
                cancellationToken: cancellationToken);
            Place(ticket, lanes, sample, admin?.Id);
            await _tickets.InsertAsync(ticket, autoSave: true, cancellationToken: cancellationToken);
            if (workLogTicket == null && sample.Assign && sample.StatusKey == TicketWorkflowStatusKeys.InProgress)
            {
                workLogTicket = ticket;
            }
        }

        if (workLogTicket != null && admin != null)
        {
            var now = DateTime.UtcNow.Date;
            int[] minutes = [30, 45, 20];
            for (var index = 0; index < minutes.Length; index++)
            {
                await _workLogs.InsertAsync(
                    new TicketWorkLog(_guids.Create(), _currentTenant.Id, workLogTicket.Id, admin.Id, now.AddDays(-index), minutes[index], sampleNote(index)),
                    autoSave: true,
                    cancellationToken: cancellationToken);
            }

            workLogTicket.SetTimeSpentMinutes(minutes.Sum());
            await _tickets.UpdateAsync(workLogTicket, autoSave: true, cancellationToken: cancellationToken);
        }

        var budgets = await _budgets.GetListAsync(budget => budget.ProjectId == project.Id, cancellationToken: cancellationToken);
        if (budgets.Count == 0)
        {
            var start = DateTime.UtcNow.Date;
            await _budgets.InsertAsync(
                new ProjectBudget(
                    _guids.Create(),
                    _currentTenant.Id,
                    project.Id,
                    epicTicketId: null,
                    moneyAmount: 5_000_000m,
                    HelpDeskBudgetCurrency.Irr,
                    hourAmount: 40m,
                    start,
                    start.AddMonths(1)),
                autoSave: true,
                cancellationToken: cancellationToken);
        }
    }

    private async Task EnsureBoardAsync(Guid projectId, LaneSet lanes, CancellationToken cancellationToken)
    {
        var boards = await _boards.GetListAsync(projectId, restrictToProjectIds: null, cancellationToken);
        var columns = new[] { lanes.New!, lanes.Doing!, lanes.Done! };
        if (boards.Count > 0)
        {
            var existing = boards[0];
            if (existing.Columns.Count == 0)
            {
                for (var index = 0; index < columns.Length; index++)
                {
                    existing.AddColumn(_guids.Create(), columns[index].Id, index, wipLimit: null);
                }

                existing.SetQuery(null);
                await _boards.UpdateAsync(existing, autoSave: true, cancellationToken: cancellationToken);
            }

            return;
        }

        var board = new TicketBoard(_guids.Create(), _currentTenant.Id, projectId, TicketBoard.DefaultName, isDefault: true, query: null, TicketBoardKind.Kanban);
        for (var index = 0; index < columns.Length; index++)
        {
            board.AddColumn(_guids.Create(), columns[index].Id, index, wipLimit: null);
        }

        await _boards.InsertAsync(board, autoSave: true, cancellationToken: cancellationToken);
    }

    private static LaneSet ResolveLanes(TicketWorkflow workflow)
    {
        var statuses = workflow.Statuses.OrderBy(status => status.SortOrder).ToList();
        var fresh = statuses.FirstOrDefault(status => status.Key is TicketWorkflowStatusKeys.New or TicketWorkflowStatusKeys.ToDo)
            ?? statuses.FirstOrDefault(status => status.IsInitial);
        var doing = statuses.FirstOrDefault(status => status.Key == TicketWorkflowStatusKeys.InProgress)
            ?? statuses.FirstOrDefault(status => !status.IsInitial && !status.IsFinal && !status.IsCancelled);
        var done = statuses.FirstOrDefault(status => status.Key is TicketWorkflowStatusKeys.Resolved or TicketWorkflowStatusKeys.Done)
            ?? statuses.FirstOrDefault(status => status.IsFinal && !status.IsCancelled);
        return new LaneSet(fresh, doing, done);
    }

    private static void Place(Ticket ticket, LaneSet lanes, Sample sample, Guid? adminId)
    {
        if (sample.StatusKey == TicketWorkflowStatusKeys.New && !sample.Assign)
        {
            return;
        }

        var now = DateTime.UtcNow;
        if (sample.Assign && adminId.HasValue && lanes.Doing != null)
        {
            ticket.AdminMoveTo(lanes.Doing, now, adminId);
            ticket.Reassign(adminId.Value, organizationUnitId: null, now, adminId);
        }

        if (sample.StatusKey == TicketWorkflowStatusKeys.Resolved && lanes.Done != null)
        {
            ticket.AdminMoveTo(lanes.Done, now, adminId);
        }
    }

    private static string sampleNote(int index) => index switch
    {
        0 => "بازبینی متن",
        1 => "اصلاح تصویر",
        _ => "مرور نهایی"
    };

    private sealed record Sample(string Subject, TicketPriority Priority, string StatusKey, bool Assign);

    private sealed record LaneSet(TicketWorkflowStatus? New, TicketWorkflowStatus? Doing, TicketWorkflowStatus? Done);
}
