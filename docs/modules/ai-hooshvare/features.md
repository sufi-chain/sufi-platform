# AI Hooshvare Features

AI Hooshvare stores assistant definitions, runtime configuration, and the management UI that runs on the SufiAI workspace runtime.

## Implemented surface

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

## Routes

- `/panel/admin/ai/hooshvare`
- `/panel/admin/ai/hooshvare/{HooshvareId:guid}/edit`
- `/panel/admin/ai/hooshvare/{HooshvareId:guid}/playground`
- `/panel/admin/ai/hooshvare/new`
- `/panel/ai/agents`
- `/panel/ai/agents/{AgentKey}`
- `/panel/ai/agents/{AgentKey}/edit`
- `/panel/ai/agents/new`

## Feature names

- `SufiAI.Hooshvare`
- `SufiAI.Hooshvare.AgentAccessCeiling`
- `SufiAI.Hooshvare.Agents`
- `SufiAI.Hooshvare.Enable`
- `SufiAI.Hooshvare.MaxDefinitions`
- `SufiAI.Hooshvare.MaxTokensPerTenantPerDay`
- `SufiAI.IranMcp`