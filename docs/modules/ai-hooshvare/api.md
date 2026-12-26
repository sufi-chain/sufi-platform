# AI Hooshvare API

Generated from the composition host Swagger document at `/swagger/v1/swagger.json`.
Each row is a real method and path. Do not invent routes.

## HooshvareCatalog

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/catalog` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/catalog/by-key/{key}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/catalog/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/catalog/{id}/existing` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## HooshvareContextUsage

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/ai/hooshvare/context/desk-turns` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/context/sessions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/hooshvare/context/{sessionId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/context/{sessionId}/clear` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/context/{sessionId}/desk` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/context/{sessionId}/summarize` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/context/{sessionId}/turns` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## HooshvareDefinition

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/definitions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/definitions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/hooshvare/definitions/available-mcp-tools` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/definitions/available-rag-projects` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/definitions/my-pinned` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/definitions/reassign-workspace` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/ai/hooshvare/definitions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/definitions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/hooshvare/definitions/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/ai/hooshvare/definitions/{id}/pinned` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/hooshvare/definitions/{id}/platform-seed` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/definitions/{id}/platform-seed/restore-localization` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## HooshvareKnowledgeLibrary

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/{hooshvareId}/knowledge-library` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/ai/hooshvare/{hooshvareId}/knowledge-library/files/{fileId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/{hooshvareId}/knowledge-library/reindex` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/{hooshvareId}/knowledge-library/uploads` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## HooshvarePlayground

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/playground/catalog` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/playground/context-values` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/playground/definitions/{hooshvareId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `DELETE` | `/api/ai/hooshvare/playground/definitions/{hooshvareId}/override` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/playground/proposals/{proposalId}/apply` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `PUT` | `/api/ai/hooshvare/playground/proposals/{proposalId}/review` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/hooshvare/playground/sessions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/playground/sessions` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/hooshvare/playground/sessions/{sessionId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/hooshvare/playground/sessions/{sessionId}/draft` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/playground/sessions/{sessionId}/preview` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/playground/sessions/{sessionId}/proposals` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## HooshvareRagProjectBinding

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/rag-project-bindings/by-project/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/{hooshvareId}/rag-project-bindings` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/hooshvare/{hooshvareId}/rag-project-bindings` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/ai/hooshvare/{hooshvareId}/rag-project-bindings/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/hooshvare/{hooshvareId}/rag-project-bindings/{projectId}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## HooshvareRegistry

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/registry` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/registry/by-key/{key}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/hooshvare/registry/id-by-key/{key}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## HooshvareRuntime

| Method | Path | Auth | Body |
|---|---|---|---|
| `POST` | `/api/ai/hooshvare/runtime/agent-turn` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/runtime/send` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/runtime/stream` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## HooshvareUserShortcut

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/hooshvare/user-shortcuts` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/hooshvare/user-shortcuts` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/hooshvare/user-shortcuts/reset` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## MCPServer

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/mcp/servers` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/mcp/servers` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/ai/mcp/servers/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/mcp/servers/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/mcp/servers/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/mcp/servers/{id}/disable` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/mcp/servers/{id}/enable` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/mcp/servers/{id}/refresh-tools` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/mcp/servers/{id}/test-connection` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## MCPTool

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/mcp/tools` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/mcp/tools/by-name` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/mcp/tools/effect` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/mcp/tools/execute` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/mcp/tools/refresh-registry` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/mcp/tools/resolve` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |

## RAG

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/rag/availability` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/rag/document-sources` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/rag/documents/search` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/rag/workspaces/{workspaceName}/sources/{sourceName}/indexing-status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/rag/workspaces/{workspaceName}/sources/{sourceName}/start-indexing` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |

## Workspace

| Method | Path | Auth | Body |
|---|---|---|---|
| `GET` | `/api/ai/workspaces` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/workspaces` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/workspaces/assignable-tenants` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/workspaces/assignments/{assignmentId}/deactivate` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/workspaces/available-models` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/workspaces/lookup` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/workspaces/provider-profiles` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/workspaces/test-connection` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `DELETE` | `/api/ai/workspaces/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/workspaces/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/workspaces/{id}` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/workspaces/{id}/assign-to-tenant` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `GET` | `/api/ai/workspaces/{id}/assignments` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `POST` | `/api/ai/workspaces/{id}/clone` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/workspaces/{id}/convert-to-custom` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/workspaces/{id}/guardrail-status` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `PUT` | `/api/ai/workspaces/{id}/guardrails` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | JSON body |
| `POST` | `/api/ai/workspaces/{id}/host-default` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
| `GET` | `/api/ai/workspaces/{id}/readiness` | authenticated cookie; SufiBot uses loopback X-SufiBot-Secret, X-SufiBot-Email, and X-SufiBot-Phone | none |
