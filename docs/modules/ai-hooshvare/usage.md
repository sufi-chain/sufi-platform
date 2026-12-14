# AI Hooshvare Usage

AI Hooshvare stores assistant definitions, runtime configuration, and the management UI that runs on the SufiAI workspace runtime.

## Application services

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

## Blazor routes

- `/panel/admin/ai/hooshvare`
- `/panel/admin/ai/hooshvare/{HooshvareId:guid}/edit`
- `/panel/admin/ai/hooshvare/{HooshvareId:guid}/playground`
- `/panel/admin/ai/hooshvare/new`
- `/panel/ai/agents`
- `/panel/ai/agents/{AgentKey}`
- `/panel/ai/agents/{AgentKey}/edit`
- `/panel/ai/agents/new`

Permission names for those screens are in [Permissions](permissions.md).