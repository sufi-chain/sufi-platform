# AI Management Features

Map product requirements to AI Management capabilities before building a custom integration.

## Admin UI (by menu group)

### Workspaces

- **Route:** `/panel/admin/ai/workspaces`
- Create and edit workspaces for OpenAI, OpenAI-compatible, OpenRouter, Hugging Face, AvalAI, and Liara
- Load available models from provider API, test connection before save
- Configure default chat model, API key, base URL, and optional cost per 1M tokens
- Chat protocol (`OpenAIApiMode`), context window, display name, and user-selectability live on each `AIModelConfiguration`
- RAG embeddings use multimodal `AIModelConfiguration` (Embeddings); vector store is host `VectorStore:*` only. MCP/RAG authorization is hooshvare policy, not workspace configuration.

### Configuration

- **Model Configurations** (`/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations`, create `/new`, edit `/{ConfigurationId}`)
- Per-workspace models per capability (Chat, Audio, Vision, Embeddings, TTS, Image Generation, Web Search, Web Fetch)
- Route prices, context window, user-selectability, and optional custom connection

### Workspace chat

- **Workspace chat** (`/panel/admin/ai/chat`) — chat with a workspace. Saved threads are chat sessions. Anonymous threads stay in the browser session. Image, PDF, voice, and reasoning effort follow the selected chat route.

### Analytics

- **Usage Analytics** (`/panel/admin/ai/usage-analytics`) — cost, tokens, requests, success rate, breakdowns, recent logs, date range filter

### RAG

- **RAG Search** (`/panel/admin/ai/rag`) — semantic search over indexed document sources for a workspace
- **Indexing Status** (`/panel/admin/ai/indexing-status`) — list sources, start/re-index, monitor progress

### MCP

- **MCP Tools** (`/panel/admin/ai/mcp-tools`) — browse tools, view JSON schema (execution via API)
- **MCP Servers** (`/panel/admin/ai/mcp-servers`) — CRUD, enable/disable, **test connection** per server

## Developer-facing capabilities

Application services (also exposed as ABP dynamic HTTP API unless disabled):

| Service | Purpose |
|---------|---------|
| `IAIAppService` | Audio, vision, embeddings, web search/fetch, model configs, usage stats (including per-route cost) |
| `ISufiAIChatAppService` | Workspace chat send, tool chat, and stream |
| `IWorkspaceAppService` | Workspace CRUD, cached list models, test connection |
| `IAIModelCatalogAppService` | Selectable routes for the composer picker |
| `IRAGAppService` | Document sources list, search, indexing status, start indexing |
| `IMCPServerAppService` | MCP server CRUD, test connection |
| `IMCPToolAppService` | List tools, execute tool, refresh registry |
| `IMcpToolCallAuditAppService` | Read-only MCP tool-call audit list |
| `IWebResearchSettingsAppService` | Host-only web research settings |
| `IAiCreditSummaryAppService` | Tenant and host AI credit summaries |

**OpenAI-compatible HTTP API:** `POST /v1/chat/completions`, embeddings, and `GET /v1/models` via `OpenAICompatibleController`. Chat requires `SufiAI.AI.Chat` and a `WorkspaceName`. Model names map to ready workspace routes; there is no hardcoded llama/mistral list. See [API](api.md).

## AI capabilities

| Capability | Typical models | Notes |
|------------|----------------|-------|
| Chat Completion | GPT-4, GPT-3.5 | Streaming supported |
| Audio Transcription | Whisper | File upload |
| Text-to-Speech | OpenAI TTS | Play/download in test UI |
| Vision Analysis | GPT-4 Vision | Image + prompt |
| Embeddings | text-embedding-3-small | Used for RAG |
| Image Generation | DALL-E | Model config supported; limited test UI |

## File storage integration

When File-Manager is installed and `AIOptions.SeedFileStructure` is enabled, the module seeds an **AI** file structure (images, audio, video, documents) for workspace uploads. Without File-Manager, blob storage fallback applies.

## Implemented vs planned

| Area | Status |
|------|--------|
| OpenAI, OpenAI-compatible, OpenRouter, HuggingFace, AvalAI, Liara | Implemented |
| Qdrant vector store | Implemented |
| Pgvector vector store | Implemented |
| RAG embedder/vector admin UI | Embeddings live on model configurations. The vector store is host `VectorStore:*` only |
| Document source CRUD UI | Not implemented (sources registered in code) |
| MCP tool execute UI | Not implemented (API only) |

## Platform role

Shared AI platform for chat, voice, vision, and document intelligence across business modules. HelpDesk and similar products should use RAG + `ISufiAIChatAppService` for chat, and `IAIAppService` for the other capability operations, rather than duplicate provider integrations.
