using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCom.Chat.Hooshvare;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

/// <summary>
/// Falls back to the tenant default workspace from Chat settings.
/// </summary>
[RemoteService(false)]
public class DefaultChatAssistantWorkspaceResolver : IChatAssistantWorkspaceResolver, ITransientDependency
{
    protected IHooshvareCatalogAppService? HooshvareCatalogAppService { get; }
    protected ISufiAIWorkspaceCatalog? WorkspaceCatalog { get; }

    public DefaultChatAssistantWorkspaceResolver(
        IHooshvareCatalogAppService hooshvareCatalogAppService,
        ISufiAIWorkspaceCatalog workspaceCatalog)
    {
        HooshvareCatalogAppService = hooshvareCatalogAppService;
        WorkspaceCatalog = workspaceCatalog;
    }

    public DefaultChatAssistantWorkspaceResolver(IServiceProvider serviceProvider)
    {
        HooshvareCatalogAppService = serviceProvider.GetService<IHooshvareCatalogAppService>();
        WorkspaceCatalog = serviceProvider.GetService<ISufiAIWorkspaceCatalog>();
    }

    public virtual async Task<string?> ResolveWorkspaceNameAsync(ChatAssistantWorkspaceResolveContext context)
    {
        return (await ResolveAsync(context)).WorkspaceName;
    }

    public virtual async Task<ChatAssistantWorkspaceResolution> ResolveAsync(ChatAssistantWorkspaceResolveContext context)
    {
        if (!string.IsNullOrWhiteSpace(context.ExplicitWorkspaceName))
        {
            return await ResolveByNameAsync(context.ExplicitWorkspaceName.Trim());
        }

        if (context.AssistantWorkspaceId.HasValue && WorkspaceCatalog != null)
        {
            var workspace = await WorkspaceCatalog.FindByIdAsync(context.AssistantWorkspaceId.Value);
            if (!string.IsNullOrWhiteSpace(workspace?.Name))
            {
                return FromDescriptor(workspace!);
            }
        }

        if (!string.IsNullOrWhiteSpace(context.AssistantWorkspaceName))
        {
            return await ResolveByNameAsync(context.AssistantWorkspaceName.Trim());
        }

        if (HooshvareCatalogAppService is null)
        {
            return new ChatAssistantWorkspaceResolution();
        }

        var assistantId = context.AssistantId;
        if (assistantId.HasValue && assistantId.Value != Guid.Empty)
        {
            var hooshvare = await HooshvareCatalogAppService.GetAsync(assistantId.Value);
            return await FromHooshvareAsync(hooshvare.WorkspaceId, hooshvare.WorkspaceName);
        }

        var hooshvares = await HooshvareCatalogAppService.GetListAsync(new GetHooshvareCatalogInput
        {
            Kind = HooshvareKind.Assistant,
            IncludePublicOnly = true
        });

        var selected = hooshvares
            .OrderByDescending(item => string.Equals(item.Key, ChatHooshvareKeys.PublicAssistant.Key, StringComparison.Ordinal))
            .ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (selected == null)
        {
            return new ChatAssistantWorkspaceResolution();
        }

        return await FromHooshvareAsync(selected.WorkspaceId, selected.WorkspaceName);
    }

    protected virtual async Task<ChatAssistantWorkspaceResolution> ResolveByNameAsync(string workspaceName)
    {
        if (WorkspaceCatalog is null)
        {
            return new ChatAssistantWorkspaceResolution { WorkspaceName = workspaceName };
        }

        var workspace = await WorkspaceCatalog.FindAsync(workspaceName);
        if (workspace == null)
        {
            return new ChatAssistantWorkspaceResolution { WorkspaceName = workspaceName };
        }

        return FromDescriptor(workspace);
    }

    protected virtual async Task<ChatAssistantWorkspaceResolution> FromHooshvareAsync(Guid workspaceId, string? workspaceName)
    {
        if (!string.IsNullOrWhiteSpace(workspaceName))
        {
            var byName = await ResolveByNameAsync(workspaceName.Trim());
            if (byName.WorkspaceId.HasValue || !string.IsNullOrWhiteSpace(byName.WorkspaceName))
            {
                if (!byName.WorkspaceId.HasValue && workspaceId != Guid.Empty)
                {
                    byName.WorkspaceId = workspaceId;
                }

                return byName;
            }
        }

        if (WorkspaceCatalog != null)
        {
            var byId = await WorkspaceCatalog.FindByIdAsync(workspaceId);
            if (byId != null)
            {
                return FromDescriptor(byId);
            }
        }

        return new ChatAssistantWorkspaceResolution
        {
            WorkspaceId = workspaceId == Guid.Empty ? null : workspaceId,
            WorkspaceName = string.IsNullOrWhiteSpace(workspaceName) ? null : workspaceName.Trim()
        };
    }

    protected static ChatAssistantWorkspaceResolution FromDescriptor(SufiAIWorkspaceDescriptor workspace)
    {
        return new ChatAssistantWorkspaceResolution
        {
            WorkspaceId = workspace.Id == Guid.Empty ? null : workspace.Id,
            WorkspaceName = string.IsNullOrWhiteSpace(workspace.Name) ? null : workspace.Name
        };
    }
}
