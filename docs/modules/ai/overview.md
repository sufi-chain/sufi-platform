# AI Management Overview

**Experimental.** Not part of the SufiOSS v0.1.0 product.

The AI Management module provides reusable multi-modal AI capabilities for Sufi Platform applications. It is a horizontal infrastructure module: products depend on it for workspaces, model configuration, RAG indexing, usage analytics, and MCP integration instead of calling providers directly.

## What it covers

- **Workspaces** backed by OpenAI, OpenAI-compatible, OpenRouter, HuggingFace, AvalAI, or Liara
- AI capabilities on model configurations: chat completion, audio transcription, text-to-speech, vision analysis, embeddings, image generation, web search, and web fetch
- Workspace isolation for multi-tenancy and environment separation
- Model configuration with priority-based fallback per capability
- Usage tracking with token counting and cost estimation
- **RAG** (Retrieval-Augmented Generation) for semantic document search and grounded answers
- **MCP** (Model Context Protocol) for AI function calling and external tool servers
- Optional **File-Manager** integration for uploaded media

## How it fits the platform

Treat AI Management like File-Manager: a shared platform capability. Modules such as HelpDesk Knowledge Base, LiveChat, and Ticketing register document sources, index content into a workspace, and call `ISufiAIChatAppService` for chat. `IAIAppService` covers the other capability operations. Modules do not embed OpenAI SDKs.

## Admin UI structure

Under **Administration → AI Management**, pages are grouped as follows:

| Group | Pages | Route prefix |
|-------|--------|--------------|
| (standalone) | Workspaces, create, edit | `/panel/admin/ai/workspaces`, `/panel/admin/ai/workspaces/new`, `/panel/admin/ai/workspaces/{WorkspaceId}/edit` |
| Configuration | Model Configurations, create, edit | `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations`, `.../new`, `.../{ConfigurationId}` |
| (standalone) | Workspace chat | `/panel/admin/ai/chat` |
| Analytics | Usage Analytics, MCP tool call audit | `/panel/admin/ai/usage-analytics`, `/panel/admin/ai/mcp-tool-calls` |
| RAG | RAG Search, Indexing Status | `/panel/admin/ai/rag`, `/panel/admin/ai/indexing-status` |
| MCP | MCP Tools, MCP Servers | `/panel/admin/ai/mcp-tools`, `/panel/admin/ai/mcp-servers` |
| Settings | Web research redirect | `/panel/admin/ai/web-research` |

Operator workflows: [Usage](usage.md). Integrators: [API](api.md), [Extending](extending.md). Architecture: [Architecture](architecture.md).

## Where to start in source

| Package | Purpose |
|---------|---------|
| `SufiChain.SufiPlatform.SufiAI.Blazor` | Admin UI, `AIMenuContributor`, `WorkspaceSelector`, pages |
| `SufiChain.SufiPlatform.SufiAI.Application.Contracts` | DTOs and service interfaces |
| `SufiChain.SufiPlatform.SufiAI.Application` | Application services |
| `SufiChain.SufiPlatform.SufiAI.Domain` | `OpenAIProvider`, `RAGService`, `WorkspaceSyncService`, MCP registry |
| `SufiChain.SufiPlatform.SufiAI.HttpApi` | `OpenAICompatibleController` (`/v1/*`) |
| `SufiChain.SufiPlatform.SufiAI.EntityFrameworkCore` / `.MongoDB` | Persistence |

Implementation root: `modules/ai/`.
