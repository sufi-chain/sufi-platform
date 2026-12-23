# AI Management Usage

Operator workflows for the AI Management admin UI. Routes live under `/panel/admin/ai/`.

## Navigation

Open **Administration → AI Management**. The menu contains:

1. **Workspaces**
2. **Workspace chat**
3. **Usage Analytics**
4. **MCP tool call audit**
5. **RAG → RAG Search**, **Indexing Status**
6. **MCP → MCP Tools**, **MCP Servers** (host administration only)

Grant permissions per [Permissions](permissions.md) before expecting menu items to appear.

## Creating and editing workspaces

**Path:** `/panel/admin/ai/workspaces`

1. Click **New Workspace** (requires create permission). The editor opens at `/panel/admin/ai/workspaces/new`.
2. On the **Connection** tab:
   - **Provider**
   - **Name** — unique identifier used as `WorkspaceName` in API calls (e.g. `helpdesk-default`)
   - **API Base URL** and **API Key** — credentials for the selected provider
   - **Default chat model** — select from the loaded list; use **Load models** after entering the key and base URL
   - **Display name**
   - **Decisions** model when the provider supports it
   - **Input / output cost per 1M tokens** — optional fallback prices for usage analytics
   - **Allow web search**
3. On the **Guardrails** tab, set optional spend caps.
4. Click **Test connection** to verify credentials before **Save**.
5. On the grid, use **Edit** (`/panel/admin/ai/workspaces/{WorkspaceId}/edit`) or **Delete** as permitted.

**Edit page:** API key field can be left empty to keep the existing key (`HasApiKey` on the DTO indicates a key is stored). Inherited workspaces are read-only.

**RAG readiness:** Configure an **Embeddings** model under Workspace → Model configurations, and configure exactly one host vector store (`VectorStore:Qdrant` or `VectorStore:Pgvector`). RAG search and indexing require both plus a successful index run (see [Indexing](#managing-document-indexing)).

> **Provider note:** Workspaces can use OpenAI, OpenAI-compatible, OpenRouter, HuggingFace, AvalAI, or Liara.

## Configuring models

**Path:** `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations`

1. Open model configurations for a workspace.
2. Click **New Model Configuration** (`/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations/new`).
3. Set **Capability**, connection (workspace or custom endpoint/key), **Model ID**, display name, and description.
4. For a chat route, set user-selectability, image/file input, and reasoning options.
5. Set optional route prices. A route price wins over the workspace fallback cost.
6. Set max context tokens or embedding dimensions when those fields apply.
7. Edit an existing route at `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations/{ConfigurationId}`.

The list shows **Priority** and **Status**. Lower priority numbers run first. Disable a route without deleting it.

## Workspace chat

**Path:** `/panel/admin/ai/chat`  
**Permission:** `SufiAI.WorkspaceChat` to open the page. Send still requires `SufiAI.AI.Chat`.

1. Select a workspace.
2. Choose a selectable chat route when more than one exists. Image, PDF, and reasoning effort follow that route’s stored flags.
3. **Saved** keeps the thread as a chat session. **Anonymous** keeps it in the browser tab only.
4. Send a message. The reply streams through `ISufiAIChatAppService`, and usage is written to `AIUsageLog`.

## Usage analytics

**Path:** `/panel/admin/ai/usage-analytics`  
**Permission:** `SufiAI.AI`

1. Select a workspace.
2. Set **Date range** (optional).
3. Review summary cards: total cost, tokens, requests, success rate.
4. Review breakdowns by capability and model.
5. Scroll to **recent usage logs** (timestamp, capability, model, tokens, cost, latency, status, errors).
6. **Refresh** reloads data.

## Searching documents with RAG

**Path:** `/panel/admin/ai/rag`  
**Permission:** `SufiAI.RAG`

1. Select a workspace that has embedder + vector store configured and indexed sources.
2. Enter a natural-language **query**.
3. Click **Search**.
4. Results show source name, text chunk, similarity score, and metadata (e.g. title, slug when provided by the document source).

If no results appear, confirm indexing completed on [Indexing Status](#managing-document-indexing).

## Managing document indexing

**Path:** `/panel/admin/ai/indexing-status`  
**Permission:** `SufiAI.RAG` (start indexing may require `SufiAI.RAG.Index` when enforced on the action)

1. Select a workspace.
2. View registered **document sources** (e.g. `HelpDesk.KnowledgeBase` from HelpDesk KB, `Hooshvare.KnowledgeBase` from hooshvare file libraries).
3. Note document count, last indexed time, and status (Pending, Indexing, Complete, Failed).
4. Click **Start indexing** to index or re-index a source.
5. Monitor progress (progress indicator when available).

Document sources are registered by consuming modules at startup via `IRAGService.RegisterDocumentSource`. Chunking and embedding run inside AI Management during indexing.

## Managing MCP servers

**Path:** `/panel/admin/ai/mcp-servers`  
**Permissions:** view `SufiAI.MCPServers`; create/edit/delete as named

1. Select or filter by workspace.
2. **New MCP server** — name, transport (STDIO, SSE, HTTP; editable later), command/arguments or endpoint. STDIO can store an environment JSON object. Values are encrypted, are not shown again, and are not placed in the arguments. A per-user binding sends a short-lived bearer token on HTTP and SSE and is refused for STDIO.
3. **Test connection** on a row (icon button) — verifies connectivity. The row's error column shows the upstream cause.
4. Enable/disable without deleting.

## Browsing MCP tools

**Path:** `/panel/admin/ai/mcp-tools`

1. Select a workspace.
2. Browse internal and external tools (name, description, type, source, effect).
3. **View schema** opens parameter JSON schema.
4. For an external tool, an admin with `SufiAI.MCPTools.Manage` can set the effect to Read or Write. The catalog `readOnlyHint` is shown and is not applied on its own. Until an admin sets Read, the effect stays Write.
5. Tool **execution** is available through `IMCPToolAppService.ExecuteToolAsync` (API), not the admin UI yet.

## Typical validation flow

1. Create workspace → **Test connection**
2. Add model configurations per capability
3. Open **Workspace chat** at `/panel/admin/ai/chat` and send a streamed message
4. Add an Embeddings model configuration and configure exactly one host vector store → **Indexing Status** → index source → **RAG Search**
5. Optional: MCP server **Test connection**

## Why it matters

These pages let operators configure, test, and monitor AI without code changes. Product modules (HelpDesk, etc.) reuse the same workspaces and RAG indexes configured here.
