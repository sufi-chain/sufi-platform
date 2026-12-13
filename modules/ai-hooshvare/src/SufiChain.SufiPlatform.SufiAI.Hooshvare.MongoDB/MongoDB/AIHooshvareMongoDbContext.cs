using MongoDB.Driver;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using Volo.Abp.Data;

using Volo.Abp.MongoDB;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;



[ConnectionStringName(AIHooshvareDbProperties.ConnectionStringName)]

public class AIHooshvareMongoDbContext : AbpMongoDbContext, IAIHooshvareMongoDbContext

{

    public IMongoCollection<HooshvareDefinition> HooshvareDefinitions => Collection<HooshvareDefinition>();

    public IMongoCollection<HooshvareContextSession> HooshvareContextSessions => Collection<HooshvareContextSession>();

    public IMongoCollection<HooshvareContextTurn> HooshvareContextTurns => Collection<HooshvareContextTurn>();

    public IMongoCollection<HooshvareContextSegment> HooshvareContextSegments => Collection<HooshvareContextSegment>();

    public IMongoCollection<HooshvarePlaygroundSessionState> HooshvarePlaygroundSessionStates => Collection<HooshvarePlaygroundSessionState>();

    public IMongoCollection<HooshvareImprovementProposal> HooshvareImprovementProposals => Collection<HooshvareImprovementProposal>();

    public IMongoCollection<HooshvareDefinitionOverride> HooshvareDefinitionOverrides => Collection<HooshvareDefinitionOverride>();

    public IMongoCollection<HooshvareRagProjectBinding> HooshvareRagProjectBindings => Collection<HooshvareRagProjectBinding>();

    public IMongoCollection<AgentRun> AgentRuns => Collection<AgentRun>();

    public IMongoCollection<AgentToolApprovalRule> AgentToolApprovalRules => Collection<AgentToolApprovalRule>();

    public IMongoCollection<AgentToolGovernanceSettings> AgentToolGovernanceSettings => Collection<AgentToolGovernanceSettings>();

    public IMongoCollection<AgentHooshvareAddition> AgentHooshvareAdditions => Collection<AgentHooshvareAddition>();



    public IMongoCollection<AgentSemanticFactRecord> AgentSemanticFacts => Collection<AgentSemanticFactRecord>();

    public IMongoCollection<AgentEpisodicMemoryRecord> AgentEpisodicMemory => Collection<AgentEpisodicMemoryRecord>();

    public IMongoCollection<AgentRunSharedMemoryRecord> AgentRunSharedMemory => Collection<AgentRunSharedMemoryRecord>();

    public IMongoCollection<AgentWorkingMemoryRecord> AgentWorkingMemory => Collection<AgentWorkingMemoryRecord>();

    public IMongoCollection<AgentMemoryPolicyRecord> AgentMemoryPolicies => Collection<AgentMemoryPolicyRecord>();

    public IMongoCollection<AgentMemoryErasureRecord> AgentMemoryErasures => Collection<AgentMemoryErasureRecord>();

    public IMongoCollection<ChatAgentProfile> ChatAgentProfiles => Collection<ChatAgentProfile>();

    public IMongoCollection<ChatAgentSkill> ChatAgentSkills => Collection<ChatAgentSkill>();

    public IMongoCollection<ChatAgentRoutine> ChatAgentRoutines => Collection<ChatAgentRoutine>();

    public IMongoCollection<ChatAgentDeskBinding> ChatAgentDeskBindings => Collection<ChatAgentDeskBinding>();

    public IMongoCollection<ChatAgentCalendarLink> ChatAgentCalendarLinks => Collection<ChatAgentCalendarLink>();


    protected override void CreateModel(IMongoModelBuilder modelBuilder)

    {

        base.CreateModel(modelBuilder);

        modelBuilder.ConfigureSufiAIHooshvare();

    }

}

