# HelpDesk Architecture

Source folder: `modules/helpdesk`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.HelpDesk.Application` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Domain` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.WebAssembly` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Domain` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.Application` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.LiveChat.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.Application` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.Domain` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB` | Project in this module |

## Aggregates

- `AgentCapacity`
- `AgentStatus`
- `BudgetManualCostLine`
- `BudgetWorkLogBlockSetting`
- `HelpDeskProject`
- `HelpDeskProjectAccessGrant`
- `KBArticle`
- `LiveChatHandoffAudit`
- `LiveChatInboxConfig`
- `LiveChatSessionProfile`
- `NotificationPreference`
- `PersonHourlyCostRate`
- `PriorityRule`
- `ProjectBudget`
- `ProjectTicketNumberSequence`
- `RoleHourlyCostRate`
- `RoutingRule`
- `SlaPolicy`
- `Ticket`
- `TicketAutomationRule`
- `TicketBoard`
- `TicketBoardCardLayout`
- `TicketComponent`
- `TicketComponentLink`
- `TicketEvent`
- `TicketFixVersion`
- `TicketIntakeCategory`
- `TicketIntakeDraft`
- `TicketIntakeFormBinding`
- `TicketIntakeProfile`
- `TicketIssueLink`
- `TicketIssueLinkType`
- `TicketIssueType`
- `TicketNumberSequence`
- `TicketSavedFilter`
- `TicketSprint`
- `TicketSprintScopeChange`
- `TicketVersion`
- `TicketWatcher`
- `TicketWorkflow`
- `TicketWorkLog`
- `WorkQueue`

## Module classes

- `HelpDeskApplicationContractsModule`
- `HelpDeskApplicationModule`
- `HelpDeskBlazorModule`
- `HelpDeskDomainModule`
- `HelpDeskDomainSharedModule`
- `HelpDeskEntityFrameworkCoreModule`
- `HelpDeskKnowledgeBaseApplicationContractsModule`
- `HelpDeskKnowledgeBaseApplicationModule`
- `HelpDeskKnowledgeBaseBlazorModule`
- `HelpDeskKnowledgeBaseBlazorPublicModule`
- `HelpDeskKnowledgeBaseBlazorServerModule`
- `HelpDeskKnowledgeBaseBlazorWebAssemblyModule`
- `HelpDeskKnowledgeBaseDomainModule`
- `HelpDeskKnowledgeBaseDomainSharedModule`
- `HelpDeskKnowledgeBaseEntityFrameworkCoreModule`
- `HelpDeskKnowledgeBaseHttpApiClientModule`
- `HelpDeskKnowledgeBaseHttpApiModule`
- `HelpDeskKnowledgeBaseMongoDbModule`
- `HelpDeskLiveChatApplicationContractsModule`
- `HelpDeskLiveChatApplicationModule`
- `HelpDeskLiveChatBlazorModule`
- `HelpDeskLiveChatDomainModule`
- `HelpDeskLiveChatDomainSharedModule`
- `HelpDeskLiveChatEntityFrameworkCoreModule`
- `HelpDeskLiveChatHttpApiClientModule`
- `HelpDeskLiveChatHttpApiModule`
- `HelpDeskLiveChatMongoDbModule`
- `HelpDeskMongoDbModule`
- `HelpDeskTicketingApplicationContractsModule`
- `HelpDeskTicketingApplicationModule`
- `HelpDeskTicketingBlazorModule`
- `HelpDeskTicketingDomainModule`
- `HelpDeskTicketingDomainSharedModule`
- `HelpDeskTicketingEntityFrameworkCoreModule`
- `HelpDeskTicketingHttpApiClientModule`
- `HelpDeskTicketingHttpApiModule`
- `HelpDeskTicketingMongoDbModule`