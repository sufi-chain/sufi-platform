using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;
using SufiChain.SufiPlatform.SufiAI.MCP.Auth;
using SufiChain.SufiPlatform.SufiAI.MCP.Cache;
using SufiChain.SufiPlatform.SufiAI.MCP.Execution;
using SufiChain.SufiPlatform.SufiAI.MCP.External;
using SufiChain.SufiPlatform.SufiAI.MCP.Internal;
using SufiChain.SufiPlatform.SufiAI.MCP.Registry;
using SufiChain.SufiPlatform.SufiAI.RAG;
using SufiChain.SufiPlatform.SufiAI.RAG.Services;
using SufiChain.SufiPlatform.SufiAI.Storage;
namespace SufiChain.SufiPlatform.SufiAI;

[DependsOn(
    typeof(SufiChain.SufiPlatform.Tags.SufiTagsAbstractionsModule),
    typeof(AbpDddDomainModule),
    typeof(AbpCachingModule),
    typeof(SufiAIDomainSharedModule),
    typeof(SufiAIAbstractionsModule)
)]
public class SufiAIDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AITransportOptions>(context.Services.GetConfiguration().GetSection(AITransportOptions.SectionName));
        // sufi-chain#384 slice 6b: lifetime and protector purpose for the per-user external MCP token.
        Configure<McpUserTokenOptions>(context.Services.GetConfiguration().GetSection(McpUserTokenOptions.SectionName));
        context.Services.AddTransient<Web.IWebSearchService, Web.SearXngWebSearchService>();
        context.Services.AddTransient<Web.IWebContentFetcher, Web.WebContentFetcher>();
        // Register RAG service
        context.Services.AddTransient<IRAGService, RAGService>();
        
        // Register MCP services (explicit registration to ensure they're available)
        context.Services.AddSingleton<IInternalToolDiscoveryService, ReflectionToolDiscoveryService>();
        // sufi-chain#384 slice 6b: the client provider owns the transport clients so a UserScoped server
        // never shares a client between two users. Set before the registry so the registry is not asked to
        // resolve it from the root provider at runtime.
        context.Services.AddSingleton<IMCPTransportClientProvider, MCPTransportClientProvider>();
        context.Services.AddSingleton<IMCPToolRegistry, MCPToolRegistry>();
        context.Services.AddTransient<IMCPToolExecutor, MCPToolExecutionManager>();
        context.Services.AddTransient<IMCPCatalogCache, MCPCatalogCache>();
        // sufi-chain#384 slice 6a: the auditor resolves this from its own scope, so without an explicit
        // registration every audit row silently lost its correlation id (no ITransientDependency on the
        // class because it needs the resolving scope's IServiceProvider, not the root provider).
        context.Services.AddTransient<MCP.Audit.IMcpAuditCorrelationProvider, MCP.Audit.McpAuditCorrelationProvider>();
        
        // Register file storage service (conditional based on File-Manager availability)
        ConfigureFileStorage(context);
        
        // WorkspaceSyncService is auto-registered via ITransientDependency
        // WorkspaceAccessor is auto-registered via ITransientDependency
        
        // Note: MCP services are explicitly registered above instead of relying on
        // convention-based registration to ensure they're available when needed.
        // This prevents DI resolution issues in complex module dependency scenarios.
    }

    public override Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        // The DbMigrator runs module initialization before the database exists, so warming
        // the catalog here would query a non-existent DB. Skip it in the migration
        // environment; the catalog rebuilds lazily on first runtime read.
        if (context.ServiceProvider.IsDataMigrationEnvironment())
        {
            return Task.CompletedTask;
        }

        var transport = context.ServiceProvider.GetRequiredService<IOptions<AITransportOptions>>().Value;
        if (transport.SkipExternalDiscovery)
        {
            return Task.CompletedTask;
        }

        // Do not await rebuild. Unreachable MCP servers each wait the transport timeout and
        // would keep Kestrel from listening until every server fails.
        var logger = context.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger<SufiAIDomainModule>();
        var scopeFactory = context.ServiceProvider.GetRequiredService<IServiceScopeFactory>();
        logger.LogInformation("Warming MCP catalog cache at startup in the background");
        _ = Task.Run(async () =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var cache = scope.ServiceProvider.GetRequiredService<IMCPCatalogCache>();
                await cache.RebuildAsync(CancellationToken.None);
                logger.LogInformation("MCP catalog cache warmed successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to warm MCP catalog cache at startup; it will rebuild on first read");
            }
        });

        return Task.CompletedTask;
    }

    private void ConfigureFileStorage(ServiceConfigurationContext context)
    {
        // Check if File-Manager module is available by checking for FileItemManager
        var isFileManagerAvailable = context.Services.Any(d => 
            d.ServiceType.FullName?.Contains("SufiChain.SufiPlatform.FileManager.FileItems.FileItemManager") == true);

        if (isFileManagerAvailable)
        {
            // Use File-Manager integration
            context.Services.Replace(ServiceDescriptor.Transient<IAIFileStorageService, FileManagerStorageService>());
            
            // Log that File-Manager integration is enabled
            // Note: Logger not available here, will log in application initialization
        }
        else
        {
            // Fallback to blob storage
            context.Services.Replace(ServiceDescriptor.Transient<IAIFileStorageService, DefaultBlobStorageService>());
            
            // Log that fallback mode is enabled
            // Note: Logger not available here, will log in application initialization
        }
    }
}
