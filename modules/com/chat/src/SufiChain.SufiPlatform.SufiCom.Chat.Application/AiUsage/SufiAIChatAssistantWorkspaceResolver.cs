using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Resolves assistant workspace names using session metadata, explicit overrides, and tenant defaults.
/// Validates resolved names against active framework AI workspaces when possible.
/// </summary>
[RemoteService(false)]
public class SufiAIChatAssistantWorkspaceResolver : IChatAssistantWorkspaceResolver, ITransientDependency
{
    protected ISufiAIWorkspaceCatalog? WorkspaceCatalog { get; }

    protected IHooshvareCatalogAppService? HooshvareCatalogAppService { get; }

    public SufiAIChatAssistantWorkspaceResolver(
        ISufiAIWorkspaceCatalog workspaceCatalog,
        IServiceProvider serviceProvider)
    {
        WorkspaceCatalog = workspaceCatalog;
        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();
    }

    public SufiAIChatAssistantWorkspaceResolver(IServiceProvider serviceProvider)
    {
        WorkspaceCatalog = serviceProvider.GetService<ISufiAIWorkspaceCatalog>();
        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();
    }

    public virtual async Task<string?> ResolveWorkspaceNameAsync(ChatAssistantWorkspaceResolveContext context)
    {
        return (await ResolveAsync(context)).WorkspaceName;
    }

    public virtual async Task<ChatAssistantWorkspaceResolution> ResolveAsync(ChatAssistantWorkspaceResolveContext context)
    {
        var hooshvareBinding = await ResolveHooshvareWorkspaceAsync(context.AssistantId);

        if (context.AssistantWorkspaceId.HasValue)
        {
            var byId = await TryResolveHealthyAsync(context.AssistantWorkspaceId.Value);
            if (byId != null)
            {
                return byId;
            }
        }

        var candidates = new[]
        {
            Normalize(context.ExplicitWorkspaceName),
            Normalize(context.AssistantWorkspaceName),
            hooshvareBinding?.WorkspaceName
        };

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (WorkspaceCatalog is null)
            {
                continue;
            }

            var workspace = await WorkspaceCatalog.FindAsync(candidate);
            if (IsChatHealthy(workspace))
            {
                return FromDescriptor(workspace!);
            }
        }

        if (hooshvareBinding != null)
        {
            var byHooshvareId = await TryResolveHealthyAsync(hooshvareBinding.WorkspaceId);
            if (byHooshvareId != null)
            {
                return byHooshvareId;
            }
        }

        return new ChatAssistantWorkspaceResolution();
    }

    protected virtual async Task<HooshvareCatalogItemDto?> ResolveHooshvareWorkspaceAsync(Guid? assistantId)
    {
        if (HooshvareCatalogAppService is null)
        {
            return null;
        }

        if (assistantId.HasValue && assistantId.Value != Guid.Empty)
        {
            return await HooshvareCatalogAppService.GetAsync(assistantId.Value);
        }

        var hooshvares = await HooshvareCatalogAppService.GetListAsync(new GetHooshvareCatalogInput
        {
            Kind = HooshvareKind.Assistant,
            IncludePublicOnly = true
        });

        return hooshvares
            .OrderByDescending(item => string.Equals(item.Key, ChatHooshvareKeys.PublicAssistant.Key, StringComparison.Ordinal))
            .ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    protected virtual async Task<ChatAssistantWorkspaceResolution?> TryResolveHealthyAsync(Guid workspaceId)
    {
        if (WorkspaceCatalog is null)
        {
            return null;
        }

        var workspace = await WorkspaceCatalog.FindByIdAsync(workspaceId);
        return IsChatHealthy(workspace) ? FromDescriptor(workspace!) : null;
    }

    protected static ChatAssistantWorkspaceResolution FromDescriptor(SufiAIWorkspaceDescriptor workspace)
    {
        return new ChatAssistantWorkspaceResolution
        {
            WorkspaceId = workspace.Id == Guid.Empty ? null : workspace.Id,
            WorkspaceName = workspace.Name
        };
    }

    protected static bool IsChatHealthy(SufiAIWorkspaceDescriptor? workspace)
    {
        return workspace != null
               && workspace.IsActive
               && workspace.IsReady
               && workspace.Capabilities.Contains(SufiAICapability.Chat);
    }

    protected static string? Normalize(string? workspaceName)
    {
        return string.IsNullOrWhiteSpace(workspaceName) ? null : workspaceName.Trim();
    }
}
