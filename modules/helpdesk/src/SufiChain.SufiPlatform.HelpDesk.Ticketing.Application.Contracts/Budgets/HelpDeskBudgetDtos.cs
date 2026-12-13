using System;
using System.Collections.Generic;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public class HelpDeskBudgetProjectChoiceDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class HelpDeskBudgetProjectOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal PlannedMoney { get; set; }

    public decimal ActualMoney { get; set; }

    public decimal ForecastMoney { get; set; }

    public string? Currency { get; set; }
}

public class GetHelpDeskBudgetReportInput
{
    public Guid ProjectId { get; set; }

    public Guid? EpicTicketId { get; set; }
}

public class HelpDeskBudgetReportDto
{
    public Guid ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public Guid? EpicTicketId { get; set; }

    public bool BlockWorkLogsWhenOverBudget { get; set; }

    public bool AnyOverBudget { get; set; }

    public bool AnyForecastOver { get; set; }

    public decimal ActualHours { get; set; }

    public decimal ForecastHours { get; set; }

    public List<HelpDeskBudgetEvaluationDto> Rows { get; set; } = [];

    public List<HelpDeskBudgetCurrencyTotalDto> Currencies { get; set; } = [];

    public List<HelpDeskProjectBudgetDto> Budgets { get; set; } = [];

    public List<HelpDeskHourlyRateDto> RoleRates { get; set; } = [];

    public List<HelpDeskHourlyRateDto> PersonRates { get; set; } = [];

    public List<HelpDeskManualCostLineDto> ManualCosts { get; set; } = [];
}

public class HelpDeskBudgetEvaluationDto
{
    public Guid BudgetId { get; set; }

    public Guid? EpicTicketId { get; set; }

    public HelpDeskBudgetCurrency? Currency { get; set; }

    public decimal? PlannedMoney { get; set; }

    public decimal ActualMoney { get; set; }

    public decimal ForecastMoney { get; set; }

    public decimal? PlannedHours { get; set; }

    public decimal ActualHours { get; set; }

    public decimal ForecastHours { get; set; }

    public bool IsOverBudget { get; set; }

    public bool IsForecastOver { get; set; }
}

public class HelpDeskBudgetCurrencyTotalDto
{
    public HelpDeskBudgetCurrency Currency { get; set; }

    public decimal Actual { get; set; }

    public decimal Forecast { get; set; }
}

public class HelpDeskProjectBudgetDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid? EpicTicketId { get; set; }

    public decimal? MoneyAmount { get; set; }

    public HelpDeskBudgetCurrency? Currency { get; set; }

    public decimal? HourAmount { get; set; }

    public DateTime? PeriodStart { get; set; }

    public DateTime? PeriodEnd { get; set; }
}

public class SaveHelpDeskProjectBudgetInput
{
    public Guid ProjectId { get; set; }

    public Guid? EpicTicketId { get; set; }

    public decimal? MoneyAmount { get; set; }

    public HelpDeskBudgetCurrency? Currency { get; set; }

    public decimal? HourAmount { get; set; }

    public DateTime? PeriodStart { get; set; }

    public DateTime? PeriodEnd { get; set; }
}

public class HelpDeskBudgetBlockSettingDto
{
    public Guid ProjectId { get; set; }

    public Guid? BoardId { get; set; }

    public bool BlockWorkLogsWhenOverBudget { get; set; }
}

public class SaveHelpDeskBudgetBlockSettingInput
{
    public Guid ProjectId { get; set; }

    public Guid? BoardId { get; set; }

    public bool BlockWorkLogsWhenOverBudget { get; set; }
}

public class HelpDeskHourlyRateDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid SubjectId { get; set; }

    public decimal HourlyAmount { get; set; }

    public HelpDeskBudgetCurrency Currency { get; set; }

    public DateTime? EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }
}

public class SaveHelpDeskHourlyRateInput
{
    public Guid ProjectId { get; set; }

    public Guid SubjectId { get; set; }

    public decimal HourlyAmount { get; set; }

    public HelpDeskBudgetCurrency Currency { get; set; }

    public DateTime? EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }
}

public class HelpDeskManualCostLineDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid? EpicTicketId { get; set; }

    public DateTime CostDate { get; set; }

    public decimal Amount { get; set; }

    public HelpDeskBudgetCurrency Currency { get; set; }

    public string Description { get; set; } = string.Empty;
}

public class SaveHelpDeskManualCostInput
{
    public Guid ProjectId { get; set; }

    public Guid? EpicTicketId { get; set; }

    public DateTime CostDate { get; set; }

    public decimal Amount { get; set; }

    public HelpDeskBudgetCurrency Currency { get; set; }

    public string Description { get; set; } = string.Empty;
}

public class HelpDeskBudgetReportExportDto
{
    public string FileName { get; set; } = "budget.csv";

    public string Content { get; set; } = string.Empty;
}
