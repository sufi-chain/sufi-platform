using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IJournalEntryAppService : IApplicationService
{
    Task<JournalEntryDto> CreateDraftAsync(CreateJournalEntryDto input);
    Task<JournalEntryDto> PostAsync(Guid id);
    Task<JournalEntryDto> GetAsync(Guid id);
}
