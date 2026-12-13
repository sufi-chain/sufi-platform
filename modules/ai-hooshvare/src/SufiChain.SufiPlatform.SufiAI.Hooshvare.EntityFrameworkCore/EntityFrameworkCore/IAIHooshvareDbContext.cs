using Microsoft.EntityFrameworkCore;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using Volo.Abp.Data;

using Volo.Abp.EntityFrameworkCore;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;



[ConnectionStringName(AIHooshvareDbProperties.ConnectionStringName)]

public interface IAIHooshvareDbContext : IEfCoreDbContext

{

    DbSet<HooshvareDefinition> HooshvareDefinitions { get; }

    DbSet<HooshvareContextSession> HooshvareContextSessions { get; }

    DbSet<HooshvareContextTurn> HooshvareContextTurns { get; }

    DbSet<HooshvareContextSegment> HooshvareContextSegments { get; }

    DbSet<HooshvarePlaygroundSessionState> HooshvarePlaygroundSessionStates { get; }

    DbSet<HooshvareImprovementProposal> HooshvareImprovementProposals { get; }

    DbSet<HooshvareDefinitionOverride> HooshvareDefinitionOverrides { get; }

    DbSet<HooshvareRagProjectBinding> HooshvareRagProjectBindings { get; }

    DbSet<AgentRun> AgentRuns { get; }

    DbSet<AgentRunStep> AgentRunSteps { get; }

    DbSet<AgentRunArtifact> AgentRunArtifacts { get; }

    DbSet<AgentRunAuditEntry> AgentRunAuditEntries { get; }

    DbSet<AgentRunSideEffect> AgentRunSideEffects { get; }

    DbSet<AgentToolApprovalRule> AgentToolApprovalRules { get; }

    DbSet<AgentToolGovernanceSettings> AgentToolGovernanceSettings { get; }

    DbSet<AgentHooshvareAddition> AgentHooshvareAdditions { get; }

    DbSet<AgentSemanticFactRecord> AgentSemanticFacts { get; }

    DbSet<AgentEpisodicMemoryRecord> AgentEpisodicMemory { get; }

    DbSet<AgentRunSharedMemoryRecord> AgentRunSharedMemory { get; }

    DbSet<AgentWorkingMemoryRecord> AgentWorkingMemory { get; }

    DbSet<AgentMemoryPolicyRecord> AgentMemoryPolicies { get; }

    DbSet<AgentMemoryErasureRecord> AgentMemoryErasures { get; }

    DbSet<ChatAgentProfile> ChatAgentProfiles { get; }

    DbSet<ChatAgentSkill> ChatAgentSkills { get; }

    DbSet<ChatAgentRoutine> ChatAgentRoutines { get; }

    DbSet<ChatAgentDeskBinding> ChatAgentDeskBindings { get; }

    DbSet<ChatAgentCalendarLink> ChatAgentCalendarLinks { get; }

}
