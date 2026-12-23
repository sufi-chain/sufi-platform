# AI Management API

Integrate AI Management through application services (recommended) or the OpenAI-compatible HTTP surface.

## Application services

### IAIAppService

Multi-modal AI operations. Chat send and stream live on `ISufiAIChatAppService`.

**Audio:**

```csharp
Task<AudioTranscriptionDto> TranscribeAudioAsync(TranscribeAudioInput input);
Task<TextToSpeechDto> GenerateSpeechAsync(GenerateSpeechInput input);
```

**Vision:**

```csharp
Task<VisionAnalysisDto> AnalyzeImageAsync(AnalyzeImageInput input);
```

**Embeddings:**

```csharp
Task<EmbeddingsDto> GenerateEmbeddingsAsync(GenerateEmbeddingsInput input);
```

**Web:**

```csharp
Task<WebSearchDto> SearchWebAsync(WebSearchInput input);
Task<WebFetchDto> FetchWebAsync(WebFetchInput input);
```

**Capability check:**

```csharp
Task<bool> HasCapabilityAsync(string workspaceName, AICapabilityType capabilityType);
```

**Model configuration:**

```csharp
Task<List<AIModelConfigurationDto>> GetModelConfigurationsAsync(Guid workspaceId);
Task<AIModelConfigurationDto> CreateModelConfigurationAsync(CreateAIModelConfigurationDto input);
Task<AIModelConfigurationDto> UpdateModelConfigurationAsync(Guid id, UpdateAIModelConfigurationDto input);
Task DeleteModelConfigurationAsync(Guid id, ModelConfigurationConcurrencyDto? input = null);
Task SetWorkspaceDefaultModelConfigurationAsync(Guid id, ModelConfigurationConcurrencyDto? input = null);
Task MoveModelConfigurationAsync(Guid id, MoveAIModelConfigurationDto input);
```

**Usage:**

```csharp
Task<List<AIUsageLogDto>> GetUsageLogsAsync(Guid workspaceId, DateTime? startDate = null, DateTime? endDate = null);
Task<UsageStatisticsDto> GetUsageStatisticsAsync(Guid workspaceId, DateTime? startDate = null, DateTime? endDate = null);
```

### ISufiAIChatAppService

Workspace chat used by the admin chat page and other modules.

```csharp
Task<SufiAIChatResponseDto> SendMessageAsync(SufiAISendChatMessageInput input, CancellationToken cancellationToken = default);
Task<SufiAIChatResponseDto> SendMessageWithToolsAsync(SufiAISendChatMessageInput input);
IAsyncEnumerable<SufiAIChatResponseDto> StreamMessageAsync(SufiAISendChatMessageInput input);
```

`SufiAISendChatMessageInput` includes `WorkspaceName`, `Message`, optional `ModelConfigurationId`, `ConversationHistory`, `Temperature`, `MaxTokens`, `Attachments`, and `AllowedMcpToolNames`.

### IWorkspaceAppService

```csharp
Task<PagedResultDto<WorkspaceDto>> GetListAsync(PagedAndSortedResultRequestDto input);
Task<List<WorkspaceDto>> GetLookupAsync();
Task<List<AiProviderProfileDto>> GetProviderProfilesAsync();
Task<WorkspaceDto> GetAsync(Guid id);
Task<WorkspaceReadinessDto> GetReadinessAsync(Guid id);
Task<WorkspaceDto> CreateAsync(CreateWorkspaceDto input);
Task<WorkspaceDto> CloneAsync(Guid id, CloneWorkspaceDto input);
Task<WorkspaceDto> ConvertToCustomAsync(Guid id);
Task<WorkspaceDto> AssignToTenantAsync(Guid id, AssignWorkspaceToTenantDto input);
Task<List<WorkspaceAssignmentDto>> GetAssignmentsAsync(Guid id);
Task DeactivateAssignmentAsync(Guid assignmentId);
Task<List<AssignableTenantDto>> GetAssignableTenantsAsync();
Task<WorkspaceDto> UpdateAsync(Guid id, UpdateWorkspaceDto input);
Task<WorkspaceDto> SetHostDefaultAsync(Guid id);
Task<WorkspaceDto> UpdateGuardrailsAsync(Guid id, UpdateWorkspaceGuardrailsDto input);
Task<List<WorkspaceGuardrailStatusDto>> GetGuardrailStatusAsync(Guid id);
Task<List<OpenAIModelDto>> GetAvailableModelsAsync(GetOpenAIModelsInput input);
Task TestConnectionAsync(TestWorkspaceConnectionInput input, CancellationToken cancellationToken = default);
Task DeleteAsync(Guid id);
```

RAG uses the workspace **Embeddings** model configuration (see model-configuration APIs) and host `VectorStore:*` settings. Workspace create/update DTOs do not carry embedder/vector JSON.

### IRAGAppService

```csharp
Task<RagAvailabilityDto> GetAvailabilityAsync();
Task<List<DocumentSourceDto>> GetDocumentSourcesAsync(string? workspaceName = null);
Task<List<DocumentChunkDto>> SearchDocumentsAsync(SearchDocumentsInput input);
Task<IndexingStatusDto> GetIndexingStatusAsync(string workspaceName, string sourceName);
Task StartIndexingAsync(string workspaceName, string sourceName);
```

`SearchDocumentsInput`: `WorkspaceName`, `Query`, `MaxResults` (1–100, default 10), optional `SourceName`, and `MetadataFilters`.

### IMCPServerAppService

```csharp
Task<List<MCPServerDto>> GetListAsync();
Task<MCPServerDto> GetAsync(Guid id);
Task<MCPServerDto> CreateAsync(CreateMCPServerDto input);
Task<MCPServerDto> UpdateAsync(Guid id, UpdateMCPServerDto input);
Task DeleteAsync(Guid id);
Task EnableAsync(Guid id);
Task DisableAsync(Guid id);
Task<McpConnectionTestResult> TestConnectionAsync(Guid id);
Task<McpConnectionTestResult> RefreshServerToolsAsync(Guid id);
```

### IMCPToolAppService

```csharp
Task<List<MCPToolDto>> GetCatalogAsync();
Task<MCPToolDto?> GetAsync(string toolName);
Task<MCPToolResolutionResultDto> ResolveAsync(MCPToolResolutionRequestDto request);
Task<MCPToolExecutionResultDto> ExecuteToolAsync(MCPToolExecutionRequestDto request);
Task RefreshToolRegistryAsync();
Task SetEffectAsync(SetMcpToolEffectDto input);
```

`MCPToolExecutionRequestDto` uses `WorkspaceName`, `ToolName`, `Parameters`, and optional `SessionId`.

### IAIModelCatalogAppService

End-user selectable routes for the composer picker. Authorized with `AIPermissions.AI.Chat`.

```csharp
Task<List<AIModelRouteDto>> GetSelectableRoutesAsync(GetSelectableModelRoutesInput input);
```

`GetSelectableModelRoutesInput`: `WorkspaceId`, `CapabilityType` (default ChatCompletion), optional `HooshvareId`.
`AIModelRouteDto` omits endpoint and credentials.

### IMcpToolCallAuditAppService

Read-only tool-call audit list. Permission `SufiAI.McpAudit`.

```csharp
Task<PagedResultDto<McpToolCallAuditLogDto>> GetListAsync(GetMcpToolCallAuditLogsInput input);
```

### IWebResearchSettingsAppService

Host-only web research settings. Permission `SufiAI.WebSearchSettings`. Update requires `.Update`. Test requires `.Test`.

```csharp
Task<WebResearchSettingsDto> GetAsync();
Task UpdateAsync(UpdateWebResearchSettingsInput input);
Task<WebResearchConnectionDto> TestAsync();
```

### IAiCreditSummaryAppService

Credit summary for a tenant or, with `SufiAI.AiCredits.ViewAll`, for all tenants.

```csharp
Task<AiCreditSummaryDto?> GetAsync(Guid? tenantId = null, DateTime? periodStart = null, DateTime? periodEnd = null, CancellationToken cancellationToken = default);
Task<List<AiCreditSummaryDto>> GetAllAsync(CancellationToken cancellationToken = default);
Task<decimal> ConvertTomanToRialAsync(decimal tomanAmount, CancellationToken cancellationToken = default);
Task<string> GetThresholdLevelAsync(AiCreditSummaryDto summary, CancellationToken cancellationToken = default);
```

`IKnowledgeRelationReviewAppService` is an internal application service (`RemoteService` disabled). It is not an HTTP API.

## HTTP API

### ABP dynamic API

Application services implementing `IApplicationService` are exposed as REST endpoints by ABP conventions (area `ai`, route names derived from service/method names). Use HTTP API client proxies or OpenAPI from the host.

### OpenAICompatibleController

Explicit OpenAI-style routes (see `SufiChain.SufiPlatform.SufiAI.HttpApi`):

| Method | Route | Permission | Notes |
|--------|-------|------------|-------|
| POST | `/v1/chat/completions` | `SufiAI.AI.Chat` | `WorkspaceName` required on body; `stream` supported |
| POST | `/v1/embeddings` | `SufiAI.AI.Embeddings` | Workspace-scoped embeddings |
| GET | `/v1/models` | `SufiAI.AI.Chat` | Lists models for workspace |
| POST | `/v1/search` | `SufiAI.AI.WebSearch` | Web search |
| POST | `/v1/web/fetch` | `SufiAI.AI.WebFetch` | Web fetch |

Pass the configured workspace **name** (not GUID) on requests. `GET /v1/models` lists ready enabled chat routes (`id` = `ModelId`). `POST /v1/chat/completions` maps `request.Model` to a ready route by `ModelId`; unknown names return `model_not_found` and duplicates return `model_ambiguous`. Both chat and embeddings execute through `IAIService` (guardrails and usage logging). `IWorkspaceAccessor` / `IAIKernelAppService` are removed.

## Usage examples

### Basic chat

```csharp
var response = await _chatAppService.SendMessageAsync(new SufiAISendChatMessageInput
{
    WorkspaceName = "helpdesk-default",
    Message = "Hello"
});
```

### Streaming chat (e.g. LiveChat)

```csharp
await foreach (var chunk in _chatAppService.StreamMessageAsync(new SufiAISendChatMessageInput
{
    WorkspaceName = "helpdesk-default",
    Message = userMessage
}))
{
    // append chunk.Message
}
```

### RAG-grounded answer (HelpDesk pattern)

```csharp
var chunks = await _ragAppService.SearchDocumentsAsync(new SearchDocumentsInput
{
    WorkspaceName = "helpdesk-default",
    Query = userQuestion,
    MaxResults = 5
});

var context = string.Join("\n\n", chunks.Select(c => c.Content));

await foreach (var chunk in _chatAppService.StreamMessageAsync(new SufiAISendChatMessageInput
{
    WorkspaceName = "helpdesk-default",
    Message = userQuestion,
    ConversationHistory =
    [
        new SufiAIChatMessageDto { Role = "system", Content = $"Use this knowledge base context:\n{context}" }
    ]
}))
{
    // deliver to client
}
```

### Start KB indexing

```csharp
await _ragAppService.StartIndexingAsync("helpdesk-default", "HelpDesk.KnowledgeBase");
```

### MCP tool execution

```csharp
var result = await _mcpToolAppService.ExecuteToolAsync(new MCPToolExecutionRequestDto
{
    WorkspaceName = "helpdesk-default",
    ToolName = "get_weather",
    Parameters = new Dictionary<string, object?> { ["location"] = "Seattle" }
});
```

## Notes

- All operations are workspace- and tenant-scoped.
- Usage is logged automatically for `IAIAppService` and chat calls where implemented.
- Media uploads use File Manager structure when available.
- Do not call OpenAI directly from feature modules; use these contracts only.
