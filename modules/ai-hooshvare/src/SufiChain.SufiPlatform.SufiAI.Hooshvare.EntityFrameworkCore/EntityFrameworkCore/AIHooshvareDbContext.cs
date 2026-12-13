using Microsoft.EntityFrameworkCore;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

using Volo.Abp.Data;

using Volo.Abp.EntityFrameworkCore;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;



[ConnectionStringName(AIHooshvareDbProperties.ConnectionStringName)]

public class AIHooshvareDbContext :

    AbpDbContext<AIHooshvareDbContext>,

    IAIHooshvareDbContext

{

    public DbSet<HooshvareDefinition> HooshvareDefinitions { get; set; }

    public DbSet<HooshvareContextSession> HooshvareContextSessions { get; set; }

    public DbSet<HooshvareContextTurn> HooshvareContextTurns { get; set; }

    public DbSet<HooshvareContextSegment> HooshvareContextSegments { get; set; }

    public DbSet<HooshvarePlaygroundSessionState> HooshvarePlaygroundSessionStates { get; set; }

    public DbSet<HooshvareImprovementProposal> HooshvareImprovementProposals { get; set; }

    public DbSet<HooshvareDefinitionOverride> HooshvareDefinitionOverrides { get; set; }

    public DbSet<HooshvareRagProjectBinding> HooshvareRagProjectBindings { get; set; }

    public DbSet<AgentRun> AgentRuns { get; set; }

    public DbSet<AgentRunStep> AgentRunSteps { get; set; }

    public DbSet<AgentRunArtifact> AgentRunArtifacts { get; set; }

    public DbSet<AgentRunAuditEntry> AgentRunAuditEntries { get; set; }

    public DbSet<AgentRunSideEffect> AgentRunSideEffects { get; set; }

    public DbSet<AgentToolApprovalRule> AgentToolApprovalRules { get; set; }

    public DbSet<AgentToolGovernanceSettings> AgentToolGovernanceSettings { get; set; }

    public DbSet<AgentHooshvareAddition> AgentHooshvareAdditions { get; set; }



    public DbSet<AgentSemanticFactRecord> AgentSemanticFacts { get; set; }

    public DbSet<AgentEpisodicMemoryRecord> AgentEpisodicMemory { get; set; }

    public DbSet<AgentRunSharedMemoryRecord> AgentRunSharedMemory { get; set; }

    public DbSet<AgentWorkingMemoryRecord> AgentWorkingMemory { get; set; }

    public DbSet<AgentMemoryPolicyRecord> AgentMemoryPolicies { get; set; }

    public DbSet<AgentMemoryErasureRecord> AgentMemoryErasures { get; set; }

    public DbSet<ChatAgentProfile> ChatAgentProfiles { get; set; }

    public DbSet<ChatAgentSkill> ChatAgentSkills { get; set; }

    public DbSet<ChatAgentRoutine> ChatAgentRoutines { get; set; }

    public DbSet<ChatAgentDeskBinding> ChatAgentDeskBindings { get; set; }

    public DbSet<ChatAgentCalendarLink> ChatAgentCalendarLinks { get; set; }

    public AIHooshvareDbContext(DbContextOptions<AIHooshvareDbContext> options)

        : base(options)

    {

    }



    protected override void OnModelCreating(ModelBuilder builder)

    {

        base.OnModelCreating(builder);

        builder.ConfigureSufiAIHooshvare();

    }

}

