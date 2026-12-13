using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp.MongoDB;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;



public static class AIHooshvareMongoDbContextExtensions

{

    public static void ConfigureSufiAIHooshvare(this IMongoModelBuilder builder)

    {

        builder.Entity<HooshvareDefinition>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareDefinitions";

        });



        builder.Entity<HooshvareContextSession>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextSessions";

        });



        builder.Entity<HooshvareContextTurn>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextTurns";

        });



        builder.Entity<HooshvareContextSegment>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextSegments";

        });



        builder.Entity<HooshvarePlaygroundSessionState>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvarePlaygroundSessionStates";

        });



        builder.Entity<HooshvareImprovementProposal>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareImprovementProposals";

        });



        builder.Entity<HooshvareDefinitionOverride>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareDefinitionOverrides";

        });



        builder.Entity<HooshvareRagProjectBinding>(b =>

        {

            b.CollectionName = AIHooshvareDbProperties.DbTablePrefix + "HooshvareRagProjectBindings";

        });

        builder.ConfigureAgentFoundations();

    }

}

