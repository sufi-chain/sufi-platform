using MongoDB.Driver;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.DependencyInjection;

using Volo.Abp.MongoDB;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;



public class AIHooshvareMongoDbIndexesInitializer : ITransientDependency

{

    protected IMongoDbContextProvider<AIHooshvareMongoDbContext> DbContextProvider { get; }



    public AIHooshvareMongoDbIndexesInitializer(

        IMongoDbContextProvider<AIHooshvareMongoDbContext> dbContextProvider)

    {

        DbContextProvider = dbContextProvider;

    }



    public virtual async Task CreateIndexesAsync(CancellationToken cancellationToken = default)

    {

        var dbContext = await DbContextProvider.GetDbContextAsync();



        await CreateDefinitionIndexesAsync(

            dbContext.HooshvareDefinitions,

            cancellationToken);

        await CreatePlaygroundSessionStateIndexesAsync(

            dbContext.HooshvarePlaygroundSessionStates,

            cancellationToken);

        await CreateImprovementProposalIndexesAsync(

            dbContext.HooshvareImprovementProposals,

            cancellationToken);

        await CreateDefinitionOverrideIndexesAsync(

            dbContext.HooshvareDefinitionOverrides,

            cancellationToken);

        await CreateRagProjectBindingIndexesAsync(

            dbContext.HooshvareRagProjectBindings,

            cancellationToken);

    }



    protected virtual async Task CreateDefinitionIndexesAsync(

        IMongoCollection<HooshvareDefinition> collection,

        CancellationToken cancellationToken)

    {

        await collection.Indexes.CreateManyAsync(

            new[]

            {

                new CreateIndexModel<HooshvareDefinition>(

                    Builders<HooshvareDefinition>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.Key),

                    new CreateIndexOptions<HooshvareDefinition>

                    {

                        Unique = true,

                        PartialFilterExpression = Builders<HooshvareDefinition>.Filter.And(

                            Builders<HooshvareDefinition>.Filter.Eq(x => x.IsDeleted, false),

                            Builders<HooshvareDefinition>.Filter.Ne(x => x.Key, null),

                            Builders<HooshvareDefinition>.Filter.Ne(x => x.Key, string.Empty))

                    }),

                new CreateIndexModel<HooshvareDefinition>(

                    Builders<HooshvareDefinition>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.SourceModule))

            },

            cancellationToken);

    }



    protected virtual async Task CreatePlaygroundSessionStateIndexesAsync(

        IMongoCollection<HooshvarePlaygroundSessionState> collection,

        CancellationToken cancellationToken)

    {

        await collection.Indexes.CreateManyAsync(

            new[]

            {

                new CreateIndexModel<HooshvarePlaygroundSessionState>(

                    Builders<HooshvarePlaygroundSessionState>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.ChatSessionId),

                    new CreateIndexOptions<HooshvarePlaygroundSessionState>
                    {
                        Unique = true,
                        PartialFilterExpression = Builders<HooshvarePlaygroundSessionState>.Filter.Eq(x => x.IsDeleted, false)
                    }),

                new CreateIndexModel<HooshvarePlaygroundSessionState>(

                    Builders<HooshvarePlaygroundSessionState>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.HooshvareId)

                        .Ascending(x => x.OwnerUserId)

                        .Descending(x => x.LastModificationTime)

                        .Descending(x => x.CreationTime))

            },

            cancellationToken);

    }



    protected virtual async Task CreateImprovementProposalIndexesAsync(

        IMongoCollection<HooshvareImprovementProposal> collection,

        CancellationToken cancellationToken)

    {

        await collection.Indexes.CreateManyAsync(

            new[]

            {

                new CreateIndexModel<HooshvareImprovementProposal>(

                    Builders<HooshvareImprovementProposal>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.ChatSessionId)

                        .Ascending(x => x.HooshvareId)

                        .Ascending(x => x.OwnerUserId)

                        .Descending(x => x.CreationTime)),

                new CreateIndexModel<HooshvareImprovementProposal>(

                    Builders<HooshvareImprovementProposal>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.HooshvareId)

                        .Ascending(x => x.Status))

            },

            cancellationToken);

    }



    protected virtual async Task CreateDefinitionOverrideIndexesAsync(

        IMongoCollection<HooshvareDefinitionOverride> collection,

        CancellationToken cancellationToken)

    {

        await collection.Indexes.CreateOneAsync(

            new CreateIndexModel<HooshvareDefinitionOverride>(

                Builders<HooshvareDefinitionOverride>.IndexKeys

                    .Ascending(x => x.TenantId)

                    .Ascending(x => x.HooshvareId),

                new CreateIndexOptions<HooshvareDefinitionOverride>
                {
                    Unique = true,
                    PartialFilterExpression = Builders<HooshvareDefinitionOverride>.Filter.Eq(x => x.IsDeleted, false)
                }),

            cancellationToken: cancellationToken);

    }



    protected virtual async Task CreateRagProjectBindingIndexesAsync(

        IMongoCollection<HooshvareRagProjectBinding> collection,

        CancellationToken cancellationToken)

    {

        await collection.Indexes.CreateManyAsync(

            new[]

            {

                new CreateIndexModel<HooshvareRagProjectBinding>(

                    Builders<HooshvareRagProjectBinding>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.HooshvareId)

                        .Ascending(x => x.ProjectId)

                        .Ascending(x => x.SourceName),

                    new CreateIndexOptions<HooshvareRagProjectBinding>
                    {
                        Unique = true,
                        PartialFilterExpression = Builders<HooshvareRagProjectBinding>.Filter.Eq(x => x.IsDeleted, false)
                    }),

                new CreateIndexModel<HooshvareRagProjectBinding>(

                    Builders<HooshvareRagProjectBinding>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.HooshvareId)

                        .Ascending(x => x.IsEnabled)),

                new CreateIndexModel<HooshvareRagProjectBinding>(

                    Builders<HooshvareRagProjectBinding>.IndexKeys

                        .Ascending(x => x.TenantId)

                        .Ascending(x => x.ProjectId)

                        .Ascending(x => x.IsEnabled))

            },

            cancellationToken);

    }

}

