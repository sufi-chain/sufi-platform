# HelpDesk Architecture

Source folder: `modules/works`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiWorks.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Blazor.WebAssembly` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.LiveChat.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.MongoDB` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB` | Project in this module |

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