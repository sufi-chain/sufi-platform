# AI Hooshvare API

## Application service contracts

- `IAgentMemoryAppService`
- `IAgentRunApprovalAppService`
- `IAgentToolApprovalAppService`
- `IChatAgentDeskAppService`
- `IChatAgentOrchestratorAppService`
- `IHooshvareCatalogAppService`
- `IHooshvareContextUsageAppService`
- `IHooshvareDefinitionAppService`
- `IHooshvareGatewaySettingsAppService`
- `IHooshvareKnowledgeLibraryAppService`
- `IHooshvarePlaygroundAppService`
- `IHooshvareRagProjectBindingAppService`
- `IHooshvareRuntimeAppService`
- `IHooshvareUserShortcutAppService`

## HTTP controllers

- `HooshvareCatalogController`
- `HooshvareContextUsageController`
- `HooshvareDefinitionController`
- `HooshvareKnowledgeLibraryController`
- `HooshvarePlaygroundController`
- `HooshvareRagProjectBindingController`
- `HooshvareRegistryController`
- `HooshvareRuntimeController`
- `HooshvareUserShortcutController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.