using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;

public interface IHelpDeskBudgetAppService : IApplicationService
{
    Task<List<HelpDeskBudgetProjectOptionDto>> GetProjectsAsync();

    Task<List<HelpDeskBudgetProjectChoiceDto>> GetProjectChoicesAsync();

    Task<HelpDeskBudgetReportDto> GetReportAsync(GetHelpDeskBudgetReportInput input);

    Task<HelpDeskBudgetReportExportDto> ExportAsync(GetHelpDeskBudgetReportInput input);

    Task<HelpDeskProjectBudgetDto> CreateBudgetAsync(SaveHelpDeskProjectBudgetInput input);

    Task<HelpDeskProjectBudgetDto> UpdateBudgetAsync(Guid id, SaveHelpDeskProjectBudgetInput input);

    Task DeleteBudgetAsync(Guid id);

    Task<HelpDeskBudgetBlockSettingDto> SaveBlockSettingAsync(SaveHelpDeskBudgetBlockSettingInput input);

    Task<HelpDeskHourlyRateDto> CreateRoleRateAsync(SaveHelpDeskHourlyRateInput input);

    Task<HelpDeskHourlyRateDto> CreatePersonRateAsync(SaveHelpDeskHourlyRateInput input);

    Task DeleteRoleRateAsync(Guid id);

    Task DeletePersonRateAsync(Guid id);

    Task<HelpDeskManualCostLineDto> CreateManualCostAsync(SaveHelpDeskManualCostInput input);

    Task DeleteManualCostAsync(Guid id);
}
