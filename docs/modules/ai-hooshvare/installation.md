# AI Hooshvare Installation

CLI module id: `ai-hooshvare`.

CLI feature dependencies: ai, file-manager.

## Module classes

Depend on the module class that matches the host layer you are composing:

- `SufiAIHooshvareApplicationContractsModule`
- `SufiAIHooshvareApplicationModule`
- `SufiAIHooshvareBlazorModule`
- `SufiAIHooshvareBlazorPublicModule`
- `SufiAIHooshvareBlazorServerModule`
- `SufiAIHooshvareBlazorWebAssemblyModule`
- `SufiAIHooshvareDomainModule`
- `SufiAIHooshvareDomainSharedModule`
- `SufiAIHooshvareEntityFrameworkCoreModule`
- `SufiAIHooshvareHttpApiClientModule`
- `SufiAIHooshvareHttpApiModule`
- `SufiAIHooshvareMongoDBModule`

Add one persistence module when [Architecture](architecture.md) lists both EF Core and MongoDB. Do not add both for the same database.

Generated solutions select modules through `sufi new`. Exclude a catalog module with `--exclude-modules` when you do not want it in that solution.