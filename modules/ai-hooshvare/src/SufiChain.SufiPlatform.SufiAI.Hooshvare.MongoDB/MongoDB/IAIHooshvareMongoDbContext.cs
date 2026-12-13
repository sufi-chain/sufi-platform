using MongoDB.Driver;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using Volo.Abp.Data;

using Volo.Abp.MongoDB;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.MongoDB;



[ConnectionStringName(AIHooshvareDbProperties.ConnectionStringName)]

public interface IAIHooshvareMongoDbContext : IAbpMongoDbContext

{

    IMongoCollection<HooshvareDefinition> HooshvareDefinitions { get; }

    IMongoCollection<HooshvareContextSession> HooshvareContextSessions { get; }

    IMongoCollection<HooshvareContextTurn> HooshvareContextTurns { get; }

    IMongoCollection<HooshvareContextSegment> HooshvareContextSegments { get; }

    IMongoCollection<HooshvarePlaygroundSessionState> HooshvarePlaygroundSessionStates { get; }

    IMongoCollection<HooshvareImprovementProposal> HooshvareImprovementProposals { get; }

    IMongoCollection<HooshvareDefinitionOverride> HooshvareDefinitionOverrides { get; }

    IMongoCollection<HooshvareRagProjectBinding> HooshvareRagProjectBindings { get; }

    IMongoCollection<AgentRun> AgentRuns { get; }

    IMongoCollection<AgentToolApprovalRule> AgentToolApprovalRules { get; }

    IMongoCollection<AgentToolGovernanceSettings> AgentToolGovernanceSettings { get; }

    IMongoCollection<AgentHooshvareAddition> AgentHooshvareAdditions { get; }

    IMongoCollection<AgentSemanticFactRecord> AgentSemanticFacts { get; }

    IMongoCollection<AgentEpisodicMemoryRecord> AgentEpisodicMemory { get; }

    IMongoCollection<AgentRunSharedMemoryRecord> AgentRunSharedMemory { get; }

    IMongoCollection<AgentWorkingMemoryRecord> AgentWorkingMemory { get; }

    IMongoCollection<AgentMemoryPolicyRecord> AgentMemoryPolicies { get; }

    IMongoCollection<AgentMemoryErasureRecord> AgentMemoryErasures { get; }

    IMongoCollection<ChatAgentProfile> ChatAgentProfiles { get; }

    IMongoCollection<ChatAgentSkill> ChatAgentSkills { get; }

    IMongoCollection<ChatAgentRoutine> ChatAgentRoutines { get; }

    IMongoCollection<ChatAgentDeskBinding> ChatAgentDeskBindings { get; }

    IMongoCollection<ChatAgentCalendarLink> ChatAgentCalendarLinks { get; }

}
