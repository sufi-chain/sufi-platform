using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Configuration;
using SufiChain.SufiPlatform.SufiAI.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareWorkspaceResolver : IHooshvareWorkspaceResolver, ITransientDependency
{
    protected ISufiAIWorkspaceCatalog WorkspaceCatalog { get; }
    protected IDefaultAiWorkspaceSeeder DefaultAiWorkspaceSeeder { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected AIOptions AIOptions { get; }
    protected ILogger<HooshvareWorkspaceResolver> Logger { get; }

    public HooshvareWorkspaceResolver(
        ISufiAIWorkspaceCatalog workspaceCatalog,
        IDefaultAiWorkspaceSeeder defaultAiWorkspaceSeeder,
        ICurrentTenant currentTenant,
        IOptions<AIOptions> aiOptions,
        ILogger<HooshvareWorkspaceResolver> logger)
    {
        WorkspaceCatalog = workspaceCatalog;
        DefaultAiWorkspaceSeeder = defaultAiWorkspaceSeeder;
        CurrentTenant = currentTenant;
        AIOptions = aiOptions.Value;
        Logger = logger;
    }

    public virtual Task<HooshvareWorkspaceBinding?> FindAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return FindBindingAsync(workspaceId, cancellationToken);
    }

    public virtual async Task<IReadOnlyDictionary<Guid, HooshvareWorkspaceBinding?>> FindManyAsync(
        IEnumerable<Guid> workspaceIds,
        CancellationToken cancellationToken = default)
    {
        var ids = workspaceIds.Distinct().ToList();
        var result = new Dictionary<Guid, HooshvareWorkspaceBinding?>();
        if (ids.Count == 0)
        {
            return result;
        }

        // One catalog list so a stale id cannot N+1 FindById (ensure + live view)
        // and so missing bindings stay soft-null for admin lists.
        List<SufiAIWorkspaceDescriptor> catalog;
        try
        {
            catalog = await WorkspaceCatalog.GetListAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            Logger.LogWarning(
                exception,
                "Failed to list AI workspaces while resolving hooshvare bindings.");
            foreach (var workspaceId in ids)
            {
                result[workspaceId] = null;
            }

            return result;
        }

        var byId = catalog.ToDictionary(workspace => workspace.Id);
        foreach (var workspaceId in ids)
        {
            if (workspaceId == Guid.Empty || !byId.TryGetValue(workspaceId, out var workspace))
            {
                if (workspaceId != Guid.Empty)
                {
                    Logger.LogDebug(
                        "Hooshvare workspace not found. WorkspaceId={WorkspaceId}",
                        workspaceId);
                }

                result[workspaceId] = null;
                continue;
            }

            result[workspaceId] = new HooshvareWorkspaceBinding
            {
                WorkspaceId = workspace.Id,
                WorkspaceName = workspace.Name,
                IsActive = workspace.IsActive,
                IsReady = workspace.IsReady,
                UseWebSearch = workspace.UseWebSearch
            };
        }

        return result;
    }

    public virtual async Task<HooshvareWorkspaceBinding> ResolveAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        var binding = await FindBindingAsync(workspaceId, cancellationToken);
        if (binding != null)
        {
            return binding;
        }

        binding = await TryResolveHostDefaultAsync(cancellationToken);
        if (binding != null)
        {
            Logger.LogDebug(
                "Resolved host default workspace for a missing hooshvare binding. RequestedWorkspaceId={WorkspaceId}, WorkspaceId={ResolvedWorkspaceId}",
                workspaceId,
                binding.WorkspaceId);
            return binding;
        }

        if (workspaceId == Guid.Empty)
        {
            Logger.LogDebug("Hooshvare workspace resolution failed because workspace id is empty.");
            throw new BusinessException(AIHooshvareErrorCodes.WorkspaceRequired);
        }

        Logger.LogDebug(
            "Hooshvare workspace not found. WorkspaceId={WorkspaceId}",
            workspaceId);
        throw new BusinessException(AIHooshvareErrorCodes.WorkspaceNotFound)
            .WithData("WorkspaceId", workspaceId);
    }

    protected virtual async Task<HooshvareWorkspaceBinding?> FindBindingAsync(
        Guid workspaceId,
        CancellationToken cancellationToken)
    {
        if (workspaceId == Guid.Empty)
        {
            return null;
        }

        Logger.LogDebug(
            "Resolving hooshvare workspace by id. WorkspaceId={WorkspaceId}",
            workspaceId);

        var workspace = await WorkspaceCatalog.FindByIdAsync(workspaceId, cancellationToken);
        if (workspace == null)
        {
            Logger.LogDebug(
                "Hooshvare workspace not found. WorkspaceId={WorkspaceId}",
                workspaceId);
            return null;
        }

        Logger.LogDebug(
            "Resolved hooshvare workspace. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}, IsActive={IsActive}, IsReady={IsReady}",
            workspace.Id,
            workspace.Name,
            workspace.IsActive,
            workspace.IsReady);

        return new HooshvareWorkspaceBinding
        {
            WorkspaceId = workspace.Id,
            WorkspaceName = workspace.Name,
            IsActive = workspace.IsActive,
            IsReady = workspace.IsReady,
            UseWebSearch = workspace.UseWebSearch
        };
    }

    /// <summary>
    /// Host hooshvares use the host default workspace.
    /// A tenant with no visible binding inherits that host default through the tenant projection.
    /// A workspace the tenant already has (dedicated or inherited) is resolved earlier by id
    /// and is not replaced here.
    /// </summary>
    protected virtual async Task<HooshvareWorkspaceBinding?> TryResolveHostDefaultAsync(
        CancellationToken cancellationToken)
    {
        if (CurrentTenant.Id is Guid tenantId)
        {
            var inheritedId = await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync(tenantId, cancellationToken);
            if (!inheritedId.HasValue || inheritedId.Value == Guid.Empty)
            {
                Logger.LogDebug(
                    "Tenant {TenantId} has no inherited host default workspace.",
                    tenantId);
                return null;
            }

            var inherited = await FindBindingAsync(inheritedId.Value, cancellationToken);
            if (inherited != null)
            {
                Logger.LogDebug(
                    "Resolved inherited host default workspace for tenant {TenantId}. WorkspaceId={WorkspaceId}, WorkspaceName={WorkspaceName}",
                    tenantId,
                    inherited.WorkspaceId,
                    inherited.WorkspaceName);
                return inherited;
            }

            return null;
        }

        var ensuredId = await DefaultAiWorkspaceSeeder.EnsureDefaultWorkspaceAsync(cancellationToken);
        if (ensuredId.HasValue && ensuredId.Value != Guid.Empty)
        {
            var ensured = await FindBindingAsync(ensuredId.Value, cancellationToken);
            if (ensured != null)
            {
                return ensured;
            }
        }

        var name = string.IsNullOrWhiteSpace(AIOptions.DefaultWorkspace.Name)
            ? AIWorkspaceNames.Default
            : AIOptions.DefaultWorkspace.Name.Trim();
        var byName = await WorkspaceCatalog.FindAsync(name, cancellationToken);
        if (byName == null)
        {
            return null;
        }

        return new HooshvareWorkspaceBinding
        {
            WorkspaceId = byName.Id,
            WorkspaceName = byName.Name,
            IsActive = byName.IsActive,
            IsReady = byName.IsReady,
            UseWebSearch = byName.UseWebSearch
        };
    }
}
