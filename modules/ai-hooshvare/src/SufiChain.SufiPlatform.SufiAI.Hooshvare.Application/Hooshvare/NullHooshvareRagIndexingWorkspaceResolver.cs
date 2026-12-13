using Volo.Abp.DependencyInjection;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



/// <summary>

/// Default when no product module owns project RAG indexes: the runtime keeps searching the

/// hooshvare's own workspace with the <c>projectId</c> filter.

/// </summary>

[Dependency(TryRegister = true)]

[ExposeServices(typeof(IHooshvareRagIndexingWorkspaceResolver))]

public class NullHooshvareRagIndexingWorkspaceResolver : IHooshvareRagIndexingWorkspaceResolver, ITransientDependency

{

    public virtual Task<HooshvareRagIndexingWorkspace?> ResolveAsync(

        Guid projectId,

        string sourceName,

        CancellationToken cancellationToken = default)

    {

        return Task.FromResult<HooshvareRagIndexingWorkspace?>(null);

    }

}

