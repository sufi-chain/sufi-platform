using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Localization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public class HelpDeskBudgetAlertService : ITransientDependency
{
    private readonly IRepository<ProjectBudget, Guid> _budgets;
    private readonly HelpDeskBudgetAdminDirectory _admins;
    private readonly IServiceProvider _services;
    private readonly IStringLocalizer<TicketingResource> _localizer;
    private readonly ILogger<HelpDeskBudgetAlertService> _logger;

    public HelpDeskBudgetAlertService(
        IRepository<ProjectBudget, Guid> budgets,
        HelpDeskBudgetAdminDirectory admins,
        IServiceProvider services,
        IStringLocalizer<TicketingResource> localizer,
        ILogger<HelpDeskBudgetAlertService> logger)
    {
        _budgets = budgets;
        _admins = admins;
        _services = services;
        _localizer = localizer;
        _logger = logger;
    }

    public virtual async Task RefreshAsync(
        HelpDeskBudgetLedger ledger,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var document = HelpDeskBudgetMath.Build(ledger, epicId: null);
            foreach (var budget in ledger.Budgets)
            {
                var row = document.Budgets.FirstOrDefault(item => item.BudgetId == budget.Id);
                if (row == null)
                {
                    continue;
                }

                var plan = HelpDeskBudgetMath.PlanAlerts(
                    row.IsOverBudget,
                    row.IsForecastOver,
                    budget.OverBudgetNotified,
                    budget.ForecastOverNotified);
                var changed = false;
                if (plan.NotifyActual)
                {
                    await NotifyAsync(
                        budget,
                        projectName,
                        "Ticketing:BudgetOverNotificationTitle",
                        "Ticketing:BudgetOverNotificationBody",
                        "BudgetOver",
                        cancellationToken);
                    budget.MarkOverBudgetNotified();
                    changed = true;
                }
                else if (plan.ClearActual)
                {
                    budget.ClearOverBudgetNotified();
                    changed = true;
                }

                if (plan.NotifyForecastOnly)
                {
                    await NotifyAsync(
                        budget,
                        projectName,
                        "Ticketing:BudgetForecastOverNotificationTitle",
                        "Ticketing:BudgetForecastOverNotificationBody",
                        "BudgetForecastOver",
                        cancellationToken);
                    budget.MarkForecastOverNotified();
                    changed = true;
                }
                else if (plan.ClearForecastOnly)
                {
                    budget.ClearForecastOverNotified();
                    changed = true;
                }

                if (changed)
                {
                    await _budgets.UpdateAsync(budget, autoSave: true, cancellationToken);
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Budget alert refresh failed for project {ProjectId}.", ledger.ProjectId);
        }
    }

    private async Task NotifyAsync(
        ProjectBudget budget,
        string projectName,
        string titleKey,
        string bodyKey,
        string category,
        CancellationToken cancellationToken)
    {
        var publisher = _services.GetService<INotificationPublisher>();
        if (publisher == null)
        {
            return;
        }

        var recipients = await _admins.ListAsync(budget.ProjectId, cancellationToken);
        if (recipients.Count == 0)
        {
            return;
        }

        await publisher.PublishAsync(
            _localizer[titleKey, projectName],
            _localizer[bodyKey, projectName],
            recipients,
            InboxNotificationSeverity.Warning,
            category,
            TicketingConsts.NotificationSource,
            TicketingConsts.BuildBudgetReportUrl(budget.ProjectId, budget.EpicTicketId));
    }
}

public class HelpDeskBudgetWorkLogGuard : IHelpDeskBudgetWorkLogGuard, ITransientDependency
{
    private readonly HelpDeskBudgetLedgerLoader _loader;
    private readonly HelpDeskBudgetAlertService _alerts;
    private readonly IHelpDeskProjectRepository _projects;
    private readonly IFeatureChecker _features;

    public HelpDeskBudgetWorkLogGuard(
        HelpDeskBudgetLedgerLoader loader,
        HelpDeskBudgetAlertService alerts,
        IHelpDeskProjectRepository projects,
        IFeatureChecker features)
    {
        _loader = loader;
        _alerts = alerts;
        _projects = projects;
        _features = features;
    }

    public virtual async Task EnsureAllowedAsync(HelpDeskWorkLogSnapshot entry, CancellationToken cancellationToken = default)
    {
        if (entry.ProjectId == Guid.Empty || entry.Hours <= 0)
        {
            return;
        }

        if (!await _features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return;
        }

        var ledger = await _loader.LoadAsync(entry.ProjectId, cancellationToken);
        await EnforceAsync(ledger, entry, cancellationToken);
    }

    public virtual async Task EnsureEditAllowedAsync(
        HelpDeskWorkLogSnapshot previous,
        HelpDeskWorkLogSnapshot updated,
        CancellationToken cancellationToken = default)
    {
        if (updated.ProjectId == Guid.Empty)
        {
            return;
        }

        if (!await _features.IsEnabledAsync(HelpDeskFeatures.Names.Ticketing))
        {
            return;
        }

        var ledger = await _loader.LoadAsync(updated.ProjectId, cancellationToken);
        if (!HelpDeskBudgetMath.EditIncreasesHoursOrCost(ledger, previous, updated))
        {
            return;
        }

        await EnforceAsync(ledger, HelpDeskBudgetMath.EditSnapshot(ledger, updated), cancellationToken);
    }

    private async Task EnforceAsync(
        HelpDeskBudgetLedger ledger,
        HelpDeskWorkLogSnapshot entry,
        CancellationToken cancellationToken)
    {
        var blocked = HelpDeskBudgetMath.ResolveBlock(ledger.BlockSettings, entry.ProjectId, entry.BoardId);
        if (HelpDeskBudgetMath.BlocksWorkLog(blocked, ledger, entry))
        {
            throw new BusinessException(TicketingErrorCodes.BudgetWorkLogBlocked)
                .WithData("ProjectId", entry.ProjectId);
        }

        var project = await _projects.FindAsync(entry.ProjectId, cancellationToken: cancellationToken);
        await _alerts.RefreshAsync(ledger, project?.Name ?? string.Empty, cancellationToken);
    }
}

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class HelpDeskBudgetAppService : SufiApplicationService, IHelpDeskBudgetAppService
{
    private readonly HelpDeskBudgetLedgerLoader _loader;
    private readonly HelpDeskBudgetAlertService _alerts;
    private readonly IRepository<ProjectBudget, Guid> _budgets;
    private readonly IRepository<BudgetWorkLogBlockSetting, Guid> _blocks;
    private readonly IRepository<RoleHourlyCostRate, Guid> _roleRates;
    private readonly IRepository<PersonHourlyCostRate, Guid> _personRates;
    private readonly IRepository<BudgetManualCostLine, Guid> _manualCosts;
    private readonly IHelpDeskProjectRepository _projects;
    private readonly ITicketRepository _tickets;
    private readonly IRepository<TicketIssueType, Guid> _issueTypes;

    public HelpDeskBudgetAppService(
        HelpDeskBudgetLedgerLoader loader,
        HelpDeskBudgetAlertService alerts,
        IRepository<ProjectBudget, Guid> budgets,
        IRepository<BudgetWorkLogBlockSetting, Guid> blocks,
        IRepository<RoleHourlyCostRate, Guid> roleRates,
        IRepository<PersonHourlyCostRate, Guid> personRates,
        IRepository<BudgetManualCostLine, Guid> manualCosts,
        IHelpDeskProjectRepository projects,
        ITicketRepository tickets,
        IRepository<TicketIssueType, Guid> issueTypes)
    {
        _loader = loader;
        _alerts = alerts;
        _budgets = budgets;
        _blocks = blocks;
        _roleRates = roleRates;
        _personRates = personRates;
        _manualCosts = manualCosts;
        _projects = projects;
        _tickets = tickets;
        _issueTypes = issueTypes;
    }

    [Authorize(HelpDeskPermissions.Budgets.Default)]
    public virtual async Task<List<HelpDeskBudgetProjectOptionDto>> GetProjectsAsync()
    {
        var projects = await _projects.GetListAsync();
        var saved = await _budgets.GetListAsync();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        var selected = HelpDeskBudgetProjectFilter.Select(
            projects,
            scope,
            saved.Select(budget => budget.ProjectId).ToHashSet());
        var result = new List<HelpDeskBudgetProjectOptionDto>(selected.Count);
        foreach (var project in selected)
        {
            var ledger = await _loader.LoadAsync(project.Id);
            var document = HelpDeskBudgetMath.Build(ledger, epicId: null);
            var currencies = document.Budgets
                .Select(row => row.Currency)
                .Where(currency => currency.HasValue)
                .Select(currency => currency!.Value)
                .Distinct()
                .ToList();
            result.Add(new HelpDeskBudgetProjectOptionDto
            {
                Id = project.Id,
                Name = project.Name,
                PlannedMoney = document.Budgets.Sum(row => row.PlannedMoney ?? 0),
                ActualMoney = document.Budgets.Sum(row => row.ActualMoney),
                ForecastMoney = document.Budgets.Sum(row => row.ForecastMoney),
                Currency = currencies.Count == 1 ? currencies[0].ToString() : null
            });
        }

        return result;
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task<List<HelpDeskBudgetProjectChoiceDto>> GetProjectChoicesAsync()
    {
        var projects = await _projects.GetListAsync();
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        return HelpDeskBudgetProjectFilter.Choices(projects, scope)
            .Select(project => new HelpDeskBudgetProjectChoiceDto
            {
                Id = project.Id,
                Name = project.Name
            })
            .ToList();
    }

    [Authorize(HelpDeskPermissions.Budgets.Default)]
    public virtual async Task<HelpDeskBudgetReportDto> GetReportAsync(GetHelpDeskBudgetReportInput input)
    {
        var (dto, _) = await ComposeAsync(input);
        return dto;
    }

    [Authorize(HelpDeskPermissions.Budgets.Default)]
    public virtual async Task<HelpDeskBudgetReportExportDto> ExportAsync(GetHelpDeskBudgetReportInput input)
    {
        var (dto, document) = await ComposeAsync(input);
        return new HelpDeskBudgetReportExportDto
        {
            FileName = $"budget-{dto.ProjectId:N}.csv",
            Content = document.ToCsv()
        };
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task<HelpDeskProjectBudgetDto> CreateBudgetAsync(SaveHelpDeskProjectBudgetInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var epicId = await NormalizeEpicAsync(input.ProjectId, input.EpicTicketId);
        var budget = new ProjectBudget(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            epicId,
            input.MoneyAmount,
            input.Currency,
            input.HourAmount,
            input.PeriodStart,
            input.PeriodEnd);
        await _budgets.InsertAsync(budget, autoSave: true);
        await RefreshAsync(project);
        return Map(budget);
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task<HelpDeskProjectBudgetDto> UpdateBudgetAsync(Guid id, SaveHelpDeskProjectBudgetInput input)
    {
        var budget = await _budgets.GetAsync(id);
        var project = await RequireProjectAsync(budget.ProjectId);
        await RequireProjectAsync(input.ProjectId);
        if (input.ProjectId != budget.ProjectId)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetProjectNotFound);
        }

        var epicId = await NormalizeEpicAsync(budget.ProjectId, input.EpicTicketId);
        budget.Change(epicId, input.MoneyAmount, input.Currency, input.HourAmount, input.PeriodStart, input.PeriodEnd);
        await _budgets.UpdateAsync(budget, autoSave: true);
        await RefreshAsync(project);
        return Map(budget);
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task DeleteBudgetAsync(Guid id)
    {
        var budget = await _budgets.GetAsync(id);
        var project = await RequireProjectAsync(budget.ProjectId);
        await _budgets.DeleteAsync(budget, autoSave: true);
        await RefreshAsync(project);
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task<HelpDeskBudgetBlockSettingDto> SaveBlockSettingAsync(SaveHelpDeskBudgetBlockSettingInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var boardId = input.BoardId is { } board && board != Guid.Empty ? board : (Guid?)null;
        var existing = (await _blocks.GetListAsync(row => row.ProjectId == input.ProjectId))
            .FirstOrDefault(row => row.BoardId == boardId);
        if (existing == null)
        {
            existing = new BudgetWorkLogBlockSetting(
                GuidGenerator.Create(),
                CurrentTenant.Id,
                input.ProjectId,
                boardId,
                input.BlockWorkLogsWhenOverBudget);
            await _blocks.InsertAsync(existing, autoSave: true);
        }
        else
        {
            existing.SetBlocked(input.BlockWorkLogsWhenOverBudget);
            await _blocks.UpdateAsync(existing, autoSave: true);
        }

        await RefreshAsync(project);
        return new HelpDeskBudgetBlockSettingDto
        {
            ProjectId = existing.ProjectId,
            BoardId = existing.BoardId,
            BlockWorkLogsWhenOverBudget = existing.BlockWorkLogsWhenOverBudget
        };
    }

    [Authorize(HelpDeskPermissions.Budgets.ManageRates)]
    public virtual async Task<HelpDeskHourlyRateDto> CreateRoleRateAsync(SaveHelpDeskHourlyRateInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var rate = new RoleHourlyCostRate(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            input.SubjectId,
            input.HourlyAmount,
            input.Currency,
            input.EffectiveFrom,
            input.EffectiveTo);
        await _roleRates.InsertAsync(rate, autoSave: true);
        await RefreshAsync(project);
        return Map(rate.Id, rate.ProjectId, rate.RoleId, rate.HourlyAmount, rate.Currency, rate.EffectiveFrom, rate.EffectiveTo);
    }

    [Authorize(HelpDeskPermissions.Budgets.ManageRates)]
    public virtual async Task<HelpDeskHourlyRateDto> CreatePersonRateAsync(SaveHelpDeskHourlyRateInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var rate = new PersonHourlyCostRate(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            input.SubjectId,
            input.HourlyAmount,
            input.Currency,
            input.EffectiveFrom,
            input.EffectiveTo);
        await _personRates.InsertAsync(rate, autoSave: true);
        await RefreshAsync(project);
        return Map(rate.Id, rate.ProjectId, rate.UserId, rate.HourlyAmount, rate.Currency, rate.EffectiveFrom, rate.EffectiveTo);
    }

    [Authorize(HelpDeskPermissions.Budgets.ManageRates)]
    public virtual async Task DeleteRoleRateAsync(Guid id)
    {
        var rate = await _roleRates.GetAsync(id);
        var project = await RequireProjectAsync(rate.ProjectId);
        await _roleRates.DeleteAsync(rate, autoSave: true);
        await RefreshAsync(project);
    }

    [Authorize(HelpDeskPermissions.Budgets.ManageRates)]
    public virtual async Task DeletePersonRateAsync(Guid id)
    {
        var rate = await _personRates.GetAsync(id);
        var project = await RequireProjectAsync(rate.ProjectId);
        await _personRates.DeleteAsync(rate, autoSave: true);
        await RefreshAsync(project);
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task<HelpDeskManualCostLineDto> CreateManualCostAsync(SaveHelpDeskManualCostInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var epicId = await NormalizeEpicAsync(input.ProjectId, input.EpicTicketId);
        var line = new BudgetManualCostLine(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.ProjectId,
            epicId,
            input.CostDate,
            input.Amount,
            input.Currency,
            input.Description);
        await _manualCosts.InsertAsync(line, autoSave: true);
        await RefreshAsync(project);
        return Map(line);
    }

    [Authorize(HelpDeskPermissions.Budgets.Manage)]
    public virtual async Task DeleteManualCostAsync(Guid id)
    {
        var line = await _manualCosts.GetAsync(id);
        var project = await RequireProjectAsync(line.ProjectId);
        await _manualCosts.DeleteAsync(line, autoSave: true);
        await RefreshAsync(project);
    }

    private async Task<(HelpDeskBudgetReportDto Dto, HelpDeskBudgetReportDocument Document)> ComposeAsync(
        GetHelpDeskBudgetReportInput input)
    {
        var project = await RequireProjectAsync(input.ProjectId);
        var epicId = input.EpicTicketId is { } epic && epic != Guid.Empty ? epic : (Guid?)null;
        if (epicId.HasValue)
        {
            await NormalizeEpicAsync(input.ProjectId, epicId);
        }

        var ledger = await _loader.LoadAsync(input.ProjectId);
        await _alerts.RefreshAsync(ledger, project.Name);
        ledger = await _loader.LoadAsync(input.ProjectId);
        var document = HelpDeskBudgetMath.Build(ledger, epicId);
        var block = HelpDeskBudgetMath.ResolveBlock(ledger.BlockSettings, input.ProjectId, boardId: null);
        var dto = new HelpDeskBudgetReportDto
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            EpicTicketId = epicId,
            BlockWorkLogsWhenOverBudget = block,
            AnyOverBudget = document.AnyOverBudget,
            AnyForecastOver = document.AnyForecastOver,
            ActualHours = document.ActualHours,
            ForecastHours = document.ForecastHours,
            Rows = document.Budgets.Select(Map).ToList(),
            Currencies = document.Currencies.Select(row => new HelpDeskBudgetCurrencyTotalDto
            {
                Currency = row.Currency,
                Actual = row.Actual,
                Forecast = row.Forecast
            }).ToList(),
            Budgets = ledger.Budgets
                .Where(budget => epicId == null || budget.EpicTicketId == epicId)
                .Select(Map)
                .ToList(),
            RoleRates = ledger.RoleRates
                .Select(rate => Map(rate.Id, rate.ProjectId, rate.RoleId, rate.HourlyAmount, rate.Currency, rate.EffectiveFrom, rate.EffectiveTo))
                .ToList(),
            PersonRates = ledger.PersonRates
                .Select(rate => Map(rate.Id, rate.ProjectId, rate.UserId, rate.HourlyAmount, rate.Currency, rate.EffectiveFrom, rate.EffectiveTo))
                .ToList(),
            ManualCosts = ledger.ManualCosts
                .Where(line => epicId == null || line.EpicTicketId == epicId)
                .Select(Map)
                .ToList()
        };
        return (dto, document);
    }

    private async Task RefreshAsync(HelpDeskProject project)
    {
        var ledger = await _loader.LoadAsync(project.Id);
        await _alerts.RefreshAsync(ledger, project.Name);
    }

    private async Task<HelpDeskProject> RequireProjectAsync(Guid projectId)
    {
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        var project = await _projects.FindAsync(projectId);
        if (project == null)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetProjectNotFound);
        }

        return project;
    }

    private async Task<Guid?> NormalizeEpicAsync(Guid projectId, Guid? epicTicketId)
    {
        if (epicTicketId is not { } epic || epic == Guid.Empty)
        {
            return null;
        }

        var ticket = await _tickets.FindAsync(epic);
        if (ticket == null || ticket.ProjectId != projectId || ticket.IssueTypeId is not { } issueTypeId)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetEpicNotInProject);
        }

        var issueType = await _issueTypes.FindAsync(issueTypeId);
        if (issueType == null || issueType.ProjectId != projectId || issueType.Level != TicketIssueTypeLevel.Epic)
        {
            throw new BusinessException(TicketingErrorCodes.BudgetEpicNotInProject);
        }

        return epic;
    }

    private static HelpDeskProjectBudgetDto Map(ProjectBudget budget) => new()
    {
        Id = budget.Id,
        ProjectId = budget.ProjectId,
        EpicTicketId = budget.EpicTicketId,
        MoneyAmount = budget.MoneyAmount,
        Currency = budget.Currency,
        HourAmount = budget.HourAmount,
        PeriodStart = budget.PeriodStart,
        PeriodEnd = budget.PeriodEnd
    };

    private static HelpDeskBudgetEvaluationDto Map(HelpDeskBudgetEvaluation row) => new()
    {
        BudgetId = row.BudgetId,
        EpicTicketId = row.EpicTicketId,
        Currency = row.Currency,
        PlannedMoney = row.PlannedMoney,
        ActualMoney = row.ActualMoney,
        ForecastMoney = row.ForecastMoney,
        PlannedHours = row.PlannedHours,
        ActualHours = row.ActualHours,
        ForecastHours = row.ForecastHours,
        IsOverBudget = row.IsOverBudget,
        IsForecastOver = row.IsForecastOver
    };

    private static HelpDeskManualCostLineDto Map(BudgetManualCostLine line) => new()
    {
        Id = line.Id,
        ProjectId = line.ProjectId,
        EpicTicketId = line.EpicTicketId,
        CostDate = line.CostDate,
        Amount = line.Amount,
        Currency = line.Currency,
        Description = line.Description
    };

    private static HelpDeskHourlyRateDto Map(
        Guid id,
        Guid projectId,
        Guid subjectId,
        decimal hourlyAmount,
        HelpDeskBudgetCurrency currency,
        DateTime? effectiveFrom,
        DateTime? effectiveTo) => new()
    {
        Id = id,
        ProjectId = projectId,
        SubjectId = subjectId,
        HourlyAmount = hourlyAmount,
        Currency = currency,
        EffectiveFrom = effectiveFrom,
        EffectiveTo = effectiveTo
    };
}
