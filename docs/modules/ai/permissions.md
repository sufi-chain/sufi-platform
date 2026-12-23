# AI Management Permissions

The permission group is `SufiAI`.

## Permission groups

### Workspaces

- `SufiAI.Workspaces` — View workspaces
- `SufiAI.Workspaces.Create`
- `SufiAI.Workspaces.Edit`
- `SufiAI.Workspaces.Delete`

### AI operations

- `SufiAI.AI` — Base AI access
- `SufiAI.AI.Chat` — Chat and OpenAI-compatible `/v1/chat/completions` plus `/v1/models`
- `SufiAI.AI.Audio` — Audio transcription and TTS
- `SufiAI.AI.Vision` — Vision analysis
- `SufiAI.AI.Embeddings` — Embeddings generation
- `SufiAI.AI.WebSearch`
- `SufiAI.AI.WebFetch`
- `SufiAI.AI.FunctionCalling` — MCP function calling
- `SufiAI.AI.ManageConfigurations` — Model configuration UI
- `SufiAI.AI.ViewUsage` — Usage analytics

### RAG

- `SufiAI.RAG` — RAG search and indexing status pages
- `SufiAI.RAG.Manage`
- `SufiAI.RAG.Index` — Start indexing operations

### Workspace chat

- `SufiAI.WorkspaceChat` — Workspace chat page and menu. Send uses `SufiAI.AI.Chat`.

### MCP tools

- `SufiAI.MCPTools`
- `SufiAI.MCPTools.Execute`
- `SufiAI.MCPTools.Manage`

### MCP servers

- `SufiAI.MCPServers`
- `SufiAI.MCPServers.Create`
- `SufiAI.MCPServers.Edit`
- `SufiAI.MCPServers.Delete`

### Other

- `SufiAI.McpAudit`
- `SufiAI.AiCredits`
- `SufiAI.AiCredits.ViewAll`
- `SufiAI.WebSearchSettings`
- `SufiAI.WebSearchSettings.Update`
- `SufiAI.WebSearchSettings.Test`

## Page and route matrix

| Route | Page | Permission |
|-------|------|------------|
| `/panel/admin/ai/workspaces` | Workspaces | `SufiAI.Workspaces` |
| `/panel/admin/ai/workspaces/new` | Create workspace | `SufiAI.Workspaces` |
| `/panel/admin/ai/workspaces/{WorkspaceId}/edit` | Edit workspace | `SufiAI.Workspaces` |
| `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations` | Model Configurations | `SufiAI.AI.ManageConfigurations` |
| `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations/new` | Create model configuration | `SufiAI.AI.ManageConfigurations` |
| `/panel/admin/ai/workspaces/{WorkspaceId}/model-configurations/{ConfigurationId}` | Edit model configuration | `SufiAI.AI.ManageConfigurations` |
| `/panel/admin/ai/web-research` | Web research settings redirect | `SufiAI.WebSearchSettings` |
| `/panel/admin/ai/chat` | Workspace chat | `SufiAI.WorkspaceChat` |
| `/panel/admin/ai/usage-analytics` | Usage Analytics | `SufiAI.AI` |
| `/panel/admin/ai/rag` | RAG Search | `SufiAI.RAG` |
| `/panel/admin/ai/indexing-status` | Indexing Status | `SufiAI.RAG` |
| `/panel/admin/ai/mcp-tools` | MCP Tools | `SufiAI.MCPTools` |
| `/panel/admin/ai/mcp-servers` | MCP Servers | `SufiAI.MCPServers` |
| `/panel/admin/ai/mcp-tool-calls` | MCP tool call audit | `SufiAI.McpAudit` |

## Permission checking

```csharp
[Authorize(AIPermissions.Workspaces.Create)]
public virtual async Task<WorkspaceDto> CreateAsync(CreateWorkspaceDto input)
```

```razor
@attribute [Authorize(Policy = AIPermissions.Workspaces.Default)]
@inherits AIComponentBase
```
