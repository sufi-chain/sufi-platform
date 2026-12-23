# AI Management Architecture

AI Management follows Sufi Platform layered module structure with domain-driven design.

## Module packages

| Package | Responsibility |
|---------|----------------|
| `Domain.Shared` | Enums (`AICapabilityType`, `AIProviderType`, `OpenAIApiMode`, `VectorStoreType`), constants, localization |
| `Domain` | Entities, domain services, providers, RAG, MCP |
| `Application.Contracts` | DTOs, app service interfaces, `AIOptions` |
| `Application` | App service implementations, mapping |
| `HttpApi` | `OpenAICompatibleController` |
| `HttpApi.Client` | Client proxies |
| `Blazor` | Admin UI |
| `EntityFrameworkCore` / `MongoDB` | Persistence |

## Domain layer

### Entities

- `Workspace` — aggregate root: provider credentials, connection, tenancy, costs, and policy
- `AIModelConfiguration` — per-capability route: model id, protocol (`OpenAIApiMode`), context window, selectability, optional per-route cost
- `AIUsageLog` — usage and cost tracking, including `ModelConfigurationId`
- `MCPServer` — external MCP connection config
- `DocumentChunk` — RAG chunks (content + embedding metadata)

### Domain services

- `AIService` / `IAIService` — orchestrates capabilities via `IAIProvider` and model configuration
- Provider implementations for OpenAI, OpenAI-compatible, OpenRouter, HuggingFace, AvalAI, and Liara
- `RAGService` / `IRAGService` — document source registry, indexing, semantic search
- `WorkspaceSyncService` — per-request chat kernels; process-local embedding generators; distributed stamp for embedder caches. Admin model lists are cached in the application layer by connection base URL.
- `WorkspaceManager` — workspace business rules
- `MCPToolRegistry` — discovers and executes MCP tools; `ResolveAsync` persists `UpdateLastConnection`

### Repositories

- `IWorkspaceRepository`
- `IAIModelConfigurationRepository`
- `IAIUsageLogRepository`
- `IMCPServerRepository`

## Application layer

| Service | Role |
|---------|------|
| `AIAppService` | Multi-modal operations, model config CRUD, usage queries (including `CostByRoute`) |
| `WorkspaceAppService` | Workspace CRUD, cached provider model list, test connection |
| `AIModelCatalogAppService` | End-user selectable routes for the composer picker |
| `AIChatAppService` | Thin chat wrapper |
| `RAGAppService` | RAG search, indexing, source listing |
| `MCPServerAppService` / `MCPToolAppService` | MCP management and execution |
| `McpToolCallAuditAppService` | Read-only MCP tool-call audit |
| `WebResearchSettingsAppService` | Host-only web research settings |
| `AiCreditSummaryAppService` | Tenant and host AI credit summaries |

Object mapping uses Mapperly for entity ↔ DTO. `SufiAIApplicationModule` depends on `AbpMapperlyModule` and registers `AddMapperlyObjectMapper`.

## Infrastructure

### AI providers

- **Implemented:** OpenAI, OpenAI-compatible, OpenRouter, HuggingFace, AvalAI, and Liara providers

### Vector stores

- **Implemented:** Qdrant (`SufiChain.SufiPlatform.SufiAI.Qdrant`) and Pgvector (`SufiChain.SufiPlatform.SufiAI.Pgvector`)
- Configure exactly one of `VectorStore:Qdrant` or `VectorStore:Pgvector`

### File storage

- `FileManagerStorageService` when File-Manager module is available
- Blob storage fallback otherwise
- Structure key: `AI` (`AIFileStructureKeys.AI`)

## HTTP API

1. **ABP dynamic API** — conventional controllers generated from `I*AppService` in `Application.Contracts` (standard ABP remote service pattern).
2. **`OpenAICompatibleController`** — explicit routes under `/v1`:
   - `POST /v1/chat/completions` (streaming supported; `SufiAI.AI.Chat`)
   - `POST /v1/embeddings` (`SufiAI.AI.Embeddings`)
   - `GET /v1/models` (ready chat routes for `workspaceName`)
   - Requires `WorkspaceName`; executes through `IAIService`. No kernel accessor.

## Blazor layer

### Pages

All under `Pages/AI/`: Workspaces, WorkspaceEditor, WorkspaceChat, ModelConfigurations, ModelConfigurationEditor, UsageAnalytics, RAG, IndexingStatus, MCPTools, MCPServers, McpToolCallAudit, WebResearchSettingsRedirect.

### Components

- `WorkspaceSelector` — horizontal workspace cards
- `WorkspaceModelSelector` — selectable chat routes for workspace chat
- `WorkspaceConnectionFields` / `WorkspaceGuardrailForm` — workspace editor tabs
- `MCPServerModal`

### Base type

`AIComponentBase` — localization, `ExecuteWithLoadingAsync`, `LazyGetRequiredService`.

Pages use `SufiPageToolbar` for actions (platform pattern in this module).

## Key design patterns

### Workspace isolation

Operations are scoped by workspace name and tenant. Usage logs and configurations are tenant-aware.

### Priority-based fallback

`AIService` selects the enabled model with the lowest priority number for the requested capability; tries fallbacks on failure.

### On-demand workspace sync

`WorkspaceSyncService` builds per-request kernels from DB workspace rows. Embedding generators are process-local. Admin `GetAvailableModelsAsync` uses a distributed cache with a salted credential fingerprint. `ClearWorkspaceCache` invalidates both.

### RAG document sources

Modules implement `IDocumentSource` (`SourceName`, `SearchAsync`, `GetByIdAsync`, `GetTotalCountAsync`). At host startup, register with `IRAGService.RegisterDocumentSource`. Indexing chunks content and stores vectors in the configured Qdrant or Pgvector store.

**HelpDesk:** the product knowledge base registers `HelpDesk.KnowledgeBase` and indexes it through the same document-source extension points described in [Extending](extending.md).

**Hooshvares:** `Hooshvare.KnowledgeBase` serves each hooshvare's own file library, stored as a folder under `/AI/Hooshvares` in the `AI` file structure. Uploaded md, txt, docx, xlsx/xls, pdf, and image files are converted to Markdown, with a Persian-safe PDF pipeline: PdfPig text plus rendered-page vision. Only the Markdown is indexed, into the hooshvare's workspace with `meta.hooshvareId` and `meta.fileId`. Allowing `md`/`txt` on the `AI` structure also lets other AI features accept Markdown and plain-text uploads.

### MCP tool discovery

- Internal: `[SufiAiMcpTool]` on application service methods
- External: MCP servers registered per tenant

## Dependencies

- Sufi Platform framework (DDD, UI, authorization)
- `Microsoft.SemanticKernel`
- OpenAI / HTTP clients inside `OpenAIProvider`
- Qdrant or Pgvector packages when RAG is enabled
- EF Core (when EF module is used)
- File-Manager (optional)
