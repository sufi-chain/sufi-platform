using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.Tags;
using SufiChain.SufiPlatform.Authorization;
using SufiChain.SufiPlatform.Calendar;
using SufiChain.SufiPlatform.Ddd;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Localization;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiHelpDesk.Ticketing.Workers;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

[DependsOn(
    typeof(SufiTagsAbstractionsModule),
    typeof(HelpDeskTicketingDomainModule),
    typeof(HelpDeskTicketingApplicationContractsModule),
    typeof(HelpDeskApplicationModule),
    typeof(SufiDddApplicationModule),
    typeof(SufiAuthorizationModule),
    typeof(AbpBackgroundWorkersModule),
    typeof(SufiFileManagerApplicationModule),
    typeof(SufiLocalizationApplicationContractsModule),
    typeof(SufiIdentityApplicationContractsModule),
    typeof(SufiIdentityDomainModule),
    typeof(SufiCalendarDomainModule),
    typeof(SufiChain.SufiPlatform.EventBus.SufiEventBusAbstractionsModule),
    typeof(SufiFinanceInvoicingApplicationContractsModule)
)]
public class HelpDeskTicketingApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Orchestrator seam — Elsa wrapper can replace this single binding later.
        context.Services.AddTransient<ITicketAutomationOrchestrator, DefaultTicketAutomationOrchestrator>();

        // Engines with real MVP implementations self-register via
        // [Dependency(ReplaceServices = true)] on the implementation:
        //   IPriorityEngine        -> RuleBasedPriorityEngine         (Phase 4)
        //   ITicketRoutingService  -> RuleBasedTicketRoutingService   (Phase 5)
        //   IAssignmentService     -> LeastLoadAssignmentService      (Phase 7)
        //   ISlaComputationService -> CalendarSlaComputationService   (Phase 8)
        //   IEscalationEngine      -> DefaultEscalationEngine         (Phase 9)
        //   INotificationDispatcher-> DefaultNotificationDispatcher   (Phase 10)
        // All MVP engines now self-register; no no-op defaults remain.
    }

    public override async Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // SLA scanner runs only when the host enables background workers + the Ticketing feature.
        await context.AddBackgroundWorkerAsync<SlaScannerWorker>();
        await context.AddBackgroundWorkerAsync<TicketAutomationScheduleWorker>();
    }
}
