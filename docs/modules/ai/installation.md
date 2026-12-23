# AI Management Installation

Add AI Management to a Sufi Platform host application.

## Prerequisites

- .NET 10.0 SDK
- Sufi Platform host (Blazor Server or WebAssembly with server API)
- SQL or MongoDB (match your host persistence)
- OpenAI API access (workspace keys configured in admin UI)
- Optional: File-Manager module for structured media storage

## Module dependencies

In your host application module:

```csharp
[DependsOn(
    typeof(SufiAIDomainModule),
    typeof(SufiAIApplicationModule),
    typeof(SufiAIHttpApiModule),
    typeof(SufiAIBlazorModule),
    typeof(SufiAIEntityFrameworkCoreModule) // or SufiAIMongoDbModule
)]
public class YourHostModule : SufiModule
{
}
```

Reference projects from `modules/ai/` during platform development, or NuGet packages `SufiChain.SufiPlatform.SufiAI.*` in consuming solutions.

**Blazor WebAssembly:** also add `SufiAIBlazorWebAssemblyModule` on the client and `SufiAIHttpApiClientModule` for proxies.

## Database

Add AI Management to your host `DbContext` (EF) or MongoDB context configuration per module integration docs, then apply the host migrations that create the AI tables. A composition host that already ships one Initial migration per context does not add a separate AI migration.

MongoDB: collections are created on use; no EF migrations.

## Configuration

No required `appsettings.json` section for API keys. Optionally:

```csharp
Configure<AIOptions>(options =>
{
    options.SeedFileStructure = true;
});
```

See [Configuration](configuration.md).

## Permissions

In **Permission Management**, grant roles as needed—for example:

- Admin: all `SufiAI.*`
- Operator: workspaces, model config, workspace chat, RAG, usage view

See [Permissions](permissions.md).

## Verify installation

1. Run the host application.
2. Open `/panel/admin/ai/workspaces`.
3. Create a workspace: name, API key, model → **Test connection** → **Save**.
4. Open `/panel/admin/ai/chat`, select the workspace, and send a message.
5. Optional: add model configurations, including an Embeddings route, configure exactly one host vector store, index a document source, and test `/panel/admin/ai/rag`.

## File-Manager

If File-Manager is installed, enable `SeedFileStructure` so the AI file structure is seeded. Uploaded test media and integrations use that structure automatically.

## HelpDesk suite

When installing HelpDesk-style product modules, add the same AI Management dependencies to the product host and create a shared workspace, such as `helpdesk-default`, before indexing knowledge base content.
