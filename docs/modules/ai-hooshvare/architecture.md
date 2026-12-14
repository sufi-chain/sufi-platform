# AI Hooshvare Architecture

Source folder: `modules/ai-hooshvare`.

Persistence projects in this module: EF Core and MongoDB.

## Projects

| Project | Role |
| --- | --- |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Application` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Application.Contracts` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Server` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.WebAssembly` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.Domain.Shared` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.HttpApi` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.HttpApi.Client` | Project in this module |
| `SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB` | Project in this module |

## Aggregates

- `AgentEpisodicMemoryRecord`
- `AgentHooshvareAddition`
- `AgentMemoryErasureRecord`
- `AgentMemoryPolicyRecord`
- `AgentRun`
- `AgentRunSharedMemoryRecord`
- `AgentSemanticFactRecord`
- `AgentToolApprovalRule`
- `AgentToolGovernanceSettings`
- `AgentWorkingMemoryRecord`
- `ChatAgentCalendarLink`
- `ChatAgentDeskBinding`
- `ChatAgentProfile`
- `ChatAgentRoutine`
- `ChatAgentSkill`
- `HooshvareContextSegment`
- `HooshvareContextSession`
- `HooshvareContextTurn`
- `HooshvareDefinition`
- `HooshvareDefinitionOverride`
- `HooshvareImprovementProposal`
- `HooshvarePlaygroundSessionState`
- `HooshvareRagProjectBinding`

## Module classes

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