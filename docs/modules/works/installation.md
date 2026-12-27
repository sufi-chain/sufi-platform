# HelpDesk Installation

CLI module id: `helpdesk`.

CLI feature dependencies: file-manager, ai-hooshvare, com. v0.1.0 HelpDesk does not require Hooshvare. AI assistance is experimental and is not part of SufiOSS.

## Module classes

Depend on the module class that matches the host layer you are composing:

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

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.