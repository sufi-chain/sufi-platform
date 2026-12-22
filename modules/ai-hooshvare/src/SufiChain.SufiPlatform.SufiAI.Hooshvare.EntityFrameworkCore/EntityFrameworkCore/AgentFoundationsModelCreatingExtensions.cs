using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;

public static class AgentFoundationsModelCreatingExtensions
{
    public static void ConfigureAgentFoundations(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<AgentRunStep>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRunSteps", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.RunId).IsRequired();
            b.Property(x => x.Sequence).IsRequired();
            b.Property(x => x.Kind).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.ToolName).HasMaxLength(AgentFoundationsConsts.MaxToolNameLength);
            b.Property(x => x.Result).HasMaxLength(AgentFoundationsConsts.MaxStepResultLength);
            b.Property(x => x.Failure).HasMaxLength(AgentFoundationsConsts.MaxStepResultLength);
            b.HasIndex(x => new { x.RunId, x.Sequence }).IsUnique();
        });

        builder.Entity<AgentRunArtifact>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRunArtifacts", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.RunId).IsRequired();
            b.Property(x => x.Name).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxArtifactNameLength);
            b.Property(x => x.Content).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxArtifactContentLength);
            b.HasIndex(x => new { x.TenantId, x.RunId });
        });

        builder.Entity<AgentRunAuditEntry>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRunAuditEntries", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.RunId).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.Action).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxAuditActionLength);
            b.Property(x => x.Detail).HasMaxLength(AgentFoundationsConsts.MaxAuditDetailLength);
            b.HasIndex(x => new { x.RunId, x.OccurredAt });
        });

        builder.Entity<AgentRunSideEffect>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRunSideEffects", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.RunId).IsRequired();
            b.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxIdempotencyKeyLength);
            b.Property(x => x.Result).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxStepResultLength);
            b.HasIndex(x => new { x.RunId, x.IdempotencyKey }).IsUnique();
        });

        builder.Entity<AgentRun>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRuns", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Request).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxRequestLength);
            b.Property(x => x.RequestIdempotencyKey).HasMaxLength(AgentFoundationsConsts.MaxIdempotencyKeyLength);
            b.Property(x => x.RoutedAgentKey).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxAgentKeyLength);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Outcome).HasMaxLength(AgentFoundationsConsts.MaxOutcomeLength);
            b.Property(x => x.PartialResult).HasMaxLength(AgentFoundationsConsts.MaxOutcomeLength);
            b.Property(x => x.LeaseOwner).HasMaxLength(AgentFoundationsConsts.MaxLeaseOwnerLength);
            b.Property(x => x.PendingApprovalToolName).HasMaxLength(AgentFoundationsConsts.MaxToolNameLength);
            b.Property(x => x.PendingApprovalIdempotencyKey).HasMaxLength(AgentFoundationsConsts.MaxIdempotencyKeyLength);
            b.HasIndex(x => new { x.TenantId, x.RequestIdempotencyKey })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0 AND [RequestIdempotencyKey] IS NOT NULL");
            b.HasIndex(x => new { x.TenantId, x.Status });
            b.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.RunId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Artifacts).WithOne().HasForeignKey(x => x.RunId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.AuditTrail).WithOne().HasForeignKey(x => x.RunId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.SideEffects).WithOne().HasForeignKey(x => x.RunId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Steps).AutoInclude();
            b.Navigation(x => x.Artifacts).AutoInclude();
            b.Navigation(x => x.AuditTrail).AutoInclude();
            b.Navigation(x => x.SideEffects).AutoInclude();
        });

        builder.Entity<AgentToolApprovalRule>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentToolApprovalRules", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.MatchKind).IsRequired();
            b.Property(x => x.ToolName).HasMaxLength(AgentFoundationsConsts.MaxToolNameLength);
            b.Property(x => x.Category).HasMaxLength(AgentFoundationsConsts.MaxCategoryLength);
            b.HasIndex(x => new { x.TenantId, x.IsHostMinimum });
        });

        builder.Entity<AgentToolGovernanceSettings>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentToolGovernanceSettings", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.HasIndex(x => x.TenantId);
        });

        builder.Entity<AgentHooshvareAddition>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentHooshvareAdditions", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.AgentKey).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxAgentKeyLength);
            b.Property(x => x.HooshvareKey).IsRequired().HasMaxLength(AgentFoundationsConsts.MaxHooshvareKeyLength);
            b.HasIndex(x => new { x.TenantId, x.AgentKey, x.HooshvareKey }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<AgentSemanticFactRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentSemanticFacts", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.SubjectKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SubjectId).IsRequired().HasMaxLength(64);
            b.Property(x => x.FactKey).IsRequired().HasMaxLength(128);
            b.Property(x => x.FactValue).IsRequired().HasMaxLength(4000);
            b.Property(x => x.Provenance).HasMaxLength(256);
            b.HasIndex(x => new { x.TenantId, x.SubjectKind, x.SubjectId, x.FactKey });
        });

        builder.Entity<AgentEpisodicMemoryRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentEpisodicMemory", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.SubjectKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SubjectId).IsRequired().HasMaxLength(64);
            b.Property(x => x.SourceKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SourceId).IsRequired().HasMaxLength(64);
            b.Property(x => x.Excerpt).IsRequired().HasMaxLength(4000);
            b.HasIndex(x => new { x.TenantId, x.SubjectKind, x.SubjectId, x.ExpiresAt });
        });

        builder.Entity<AgentRunSharedMemoryRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentRunSharedMemory", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.RunId).IsRequired();
            b.Property(x => x.SubjectKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SubjectId).IsRequired().HasMaxLength(64);
            b.Property(x => x.MemoryKey).IsRequired().HasMaxLength(128);
            b.Property(x => x.MemoryValue).IsRequired().HasMaxLength(4000);
            b.HasIndex(x => new { x.TenantId, x.RunId, x.MemoryKey }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<AgentWorkingMemoryRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentWorkingMemory", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.SubjectKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SubjectId).IsRequired().HasMaxLength(64);
            b.Property(x => x.Summary).IsRequired().HasMaxLength(4000);
            b.HasIndex(x => new { x.TenantId, x.SubjectKind, x.SubjectId, x.SessionId });
        });

        builder.Entity<AgentMemoryPolicyRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentMemoryPolicies", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.HasIndex(x => x.TenantId).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<AgentMemoryErasureRecord>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "AgentMemoryErasures", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.SubjectKind).IsRequired().HasMaxLength(32);
            b.Property(x => x.SubjectId).IsRequired().HasMaxLength(64);
            b.HasIndex(x => new { x.TenantId, x.SubjectKind, x.SubjectId });
        });

        builder.Entity<ChatAgentProfile>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "ChatAgentProfiles", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxNameLength);
            b.Property(x => x.Key).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxKeyLength);
            b.Property(x => x.StandingInstructions).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxInstructionsLength);
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId, x.Key }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<ChatAgentSkill>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "ChatAgentSkills", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxNameLength);
            b.Property(x => x.WhenToUse).HasMaxLength(ChatAgentDeskConsts.MaxInstructionsLength);
            b.Property(x => x.Steps).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxInstructionsLength);
            b.Property(x => x.ApprovalActions).HasMaxLength(ChatAgentDeskConsts.MaxNameLength);
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId });
        });

        builder.Entity<ChatAgentRoutine>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "ChatAgentRoutines", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Instruction).IsRequired().HasMaxLength(ChatAgentDeskConsts.MaxInstructionsLength);
            b.Property(x => x.TimeZoneId).IsRequired().HasMaxLength(64);
            b.Property(x => x.EventName).HasMaxLength(ChatAgentDeskConsts.MaxNameLength);
            b.Property(x => x.SubjectRef).HasMaxLength(ChatAgentDeskConsts.MaxNameLength);
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId, x.IsPaused, x.NextRunAt });
        });

        builder.Entity<ChatAgentDeskBinding>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "ChatAgentDeskBindings", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId, x.AgentProfileId });
        });

        builder.Entity<ChatAgentCalendarLink>(b =>
        {
            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "ChatAgentCalendarLinks", AIHooshvareDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId, x.AgentProfileId, x.CalendarId });
        });
    }
}
