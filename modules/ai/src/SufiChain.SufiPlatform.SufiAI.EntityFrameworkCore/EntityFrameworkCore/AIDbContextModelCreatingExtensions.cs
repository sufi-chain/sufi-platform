using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;
using SufiChain.SufiPlatform.SufiAI.Workspaces;
using SufiChain.SufiPlatform.SufiAI.MCP.Audit;
using SufiChain.SufiPlatform.SufiAI.MCP.Entities;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.RAG;

namespace SufiChain.SufiPlatform.SufiAI.EntityFrameworkCore;

public static class AIDbContextModelCreatingExtensions
{
    public static void ConfigureSufiAI(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Knowledge.KnowledgeRelationProposal>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "KnowledgeRelationProposals", SufiAIDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TenantScopeKey).IsRequired().HasMaxLength(32);
            b.Property(x => x.ScopeType).IsRequired().HasMaxLength(96);
            b.Property(x => x.SourceType).IsRequired().HasMaxLength(96);
            b.Property(x => x.TargetType).IsRequired().HasMaxLength(96);
            b.Property(x => x.EvidenceType).IsRequired().HasMaxLength(96);
            b.Property(x => x.Reason).IsRequired().HasMaxLength(1024);
            b.Property(x => x.EvidenceVersion).IsRequired().HasMaxLength(128);
            b.Property(x => x.EvidenceSha256).IsRequired().HasMaxLength(64);
            b.Property(x => x.EvidenceLocator).IsRequired().HasMaxLength(512);
            b.Property(x => x.ReviewReason).HasMaxLength(1024);
            b.Property(x => x.RevocationReason).HasMaxLength(1024);
            b.Property(x => x.ProposedAtUtc).HasConversion(
                value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            b.Property(x => x.ReviewedAtUtc).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
            b.Property(x => x.ExpiresAtUtc).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
            b.Property(x => x.RevokedAtUtc).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
            b.HasIndex(x => new { x.TenantScopeKey, x.ProposalId, x.ProposalVersion }).IsUnique();
            b.HasIndex(x => new { x.TenantScopeKey, x.RequestId }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.State, x.ProposedAtUtc });
        });

        builder.Entity<Knowledge.KnowledgeRelationApplicationIntent>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "KnowledgeRelationApplicationIntents", SufiAIDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TenantScopeKey).IsRequired().HasMaxLength(32);
            b.Property(x => x.ScopeType).IsRequired().HasMaxLength(96);
            b.Property(x => x.SourceType).IsRequired().HasMaxLength(96);
            b.Property(x => x.TargetType).IsRequired().HasMaxLength(96);
            b.Property(x => x.Reason).IsRequired().HasMaxLength(1024);
            b.Property(x => x.FailureReason).HasMaxLength(1024);
            b.Property(x => x.CreatedAtUtc).HasConversion(
                value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            b.Property(x => x.AppliedAtUtc).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
            b.Property(x => x.NeedsReviewAtUtc).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
            b.HasIndex(x => new { x.TenantId, x.State, x.CreatedAtUtc });
            b.HasIndex(x => new { x.TenantScopeKey, x.ProposalId, x.ProposalVersion }).IsUnique();
        });

        builder.Entity<Workspace>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "Workspaces", SufiAIDbProperties.DbSchema);
            
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();

            b.Property(x => x.Name).IsRequired().HasMaxLength(128);
            b.Property(x => x.DefaultModel).IsRequired().HasMaxLength(256);
            b.Property(x => x.ApiKey).HasMaxLength(512);
            b.Property(x => x.ApiBaseUrl).HasMaxLength(512);
            b.Property(x => x.InputCostPer1MTokens).HasPrecision(18, 8);
            b.Property(x => x.OutputCostPer1MTokens).HasPrecision(18, 8);
            b.Property(x => x.IsActive).IsRequired();
            b.Property(x => x.UseWebSearch).IsRequired();
            b.Property(x => x.IsInherited).IsRequired();
            b.Property(x => x.SourceWorkspaceId);
            b.Property(x => x.AssignmentId);
            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.SourceWorkspaceId);
            b.HasIndex(x => new { x.TenantId, x.Name })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            
            // Configure the collection navigation using the backing field
            b.HasMany(x => x.ModelConfigurations)
                .WithOne()
                .HasForeignKey(c => c.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            
            // Tell EF Core to use the private backing field for the collection
            b.Navigation(x => x.ModelConfigurations).UsePropertyAccessMode(PropertyAccessMode.Field);

            b.HasMany(x => x.Guardrails)
                .WithOne()
                .HasForeignKey(g => g.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Guardrails).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<WorkspaceAssignment>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "WorkspaceAssignments", SufiAIDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.SourceWorkspaceId).IsRequired();
            b.Property(x => x.TargetWorkspaceId).IsRequired();
            b.Property(x => x.Version).IsRequired();
            b.Property(x => x.IsActive).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SourceWorkspaceId })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<WorkspaceGuardrail>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "WorkspaceGuardrails", SufiAIDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.WorkspaceId).IsRequired();
            b.Property(x => x.Period).IsRequired();
            b.Property(x => x.AmountUsd).HasPrecision(18, 8).IsRequired();
            b.HasIndex(x => new { x.WorkspaceId, x.Period }).IsUnique();
        });
        
        builder.Entity<AIModelConfiguration>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "ModelConfigurations", SufiAIDbProperties.DbSchema);
            
            b.ConfigureByConvention();

            b.Property(x => x.WorkspaceId).IsRequired();
            b.Property(x => x.CapabilityType).IsRequired();
            b.Property(x => x.ModelId).IsRequired().HasMaxLength(256);
            b.Property(x => x.DisplayName).HasMaxLength(AIModelConfiguration.MaxDisplayNameLength);
            b.Property(x => x.Description).HasMaxLength(AIModelConfiguration.MaxDescriptionLength);
            b.Property(x => x.IsUserSelectable).IsRequired();
            b.Property(x => x.ApiEndpoint).HasMaxLength(512);
            b.Property(x => x.ApiKey).HasMaxLength(512);
            b.Property(x => x.IsEnabled).IsRequired();
            b.Property(x => x.Priority).IsRequired();
            b.Property(x => x.OpenAIApiMode).IsRequired();
            b.Property(x => x.MaxContextTokens).IsRequired();
            b.Property(x => x.InputPrice).HasPrecision(18, 8);
            b.Property(x => x.InputPriceUnit).IsRequired();
            b.Property(x => x.OutputPrice).HasPrecision(18, 8);
            b.Property(x => x.OutputPriceUnit).IsRequired();
            b.Property(x => x.AcceptsImageInput);
            b.Property(x => x.AcceptsFileInput);
            b.Property(x => x.SupportsReasoning);
            b.Property(x => x.ReasoningEfforts).HasMaxLength(512);
            b.Property(x => x.DefaultReasoningEffort).HasMaxLength(64);
            b.Property(x => x.CapabilitySource);
            b.Property(x => x.Dimensions);

            b.HasIndex(x => new { x.WorkspaceId, x.CapabilityType, x.Priority });
            b.HasIndex(x => new { x.WorkspaceId, x.CapabilityType, x.IsEnabled, x.IsUserSelectable });
            b.HasIndex(x => x.IsEnabled);
        });
        
        builder.Entity<AIUsageLog>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "UsageLogs", SufiAIDbProperties.DbSchema);
            
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.WorkspaceId).IsRequired();
            b.Property(x => x.ModelConfigurationId);
            b.Property(x => x.CapabilityType).IsRequired();
            b.Property(x => x.ModelId).IsRequired().HasMaxLength(256);
            b.Property(x => x.Provider).IsRequired();
            b.Property(x => x.InputTokens);
            b.Property(x => x.OutputTokens);
            b.Property(x => x.TotalTokens);
            b.Property(x => x.AudioSeconds).HasPrecision(18, 4);
            b.Property(x => x.CharacterCount);
            b.Property(x => x.ImageCount);
            b.Property(x => x.HasTokenUsage).IsRequired();
            b.Property(x => x.UsageUnavailableReason).HasMaxLength(256);
            b.Property(x => x.EstimatedCost).HasPrecision(18, 8);
            b.Property(x => x.IsCostCalculated).IsRequired();
            b.Property(x => x.CostCalculationNote).HasMaxLength(256);
            b.Property(x => x.LatencyMs).IsRequired();
            b.Property(x => x.IsSuccess).IsRequired();
            b.Property(x => x.ErrorMessage).HasMaxLength(2048);

            // File integration properties
            b.Property(x => x.FileId);
            b.Property(x => x.FileUrl).HasMaxLength(2048);

            // AI Credit charge tracking (A7)
            b.Property(x => x.IsSharedWorkspaceUsage).IsRequired();
            b.Property(x => x.CreditChargedAt);
            b.Property(x => x.CreditChargeBatchId);
            b.HasIndex(x => new { x.TenantId, x.IsSharedWorkspaceUsage, x.CreditChargedAt });

            b.HasIndex(x => new { x.WorkspaceId, x.CreationTime });
            b.HasIndex(x => new { x.WorkspaceId, x.ModelConfigurationId, x.CreationTime });
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.FileId);
        });
        
        builder.Entity<MCPServer>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "MCPServers", SufiAIDbProperties.DbSchema);
            
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();

            b.Property(x => x.Key).IsRequired().HasMaxLength(128);
            b.Property(x => x.Name).IsRequired().HasMaxLength(128);
            b.Property(x => x.TransportType).IsRequired();
            b.Property(x => x.Endpoint).HasMaxLength(512);
            b.Property(x => x.Command).HasMaxLength(256);
            b.Property(x => x.ArgumentsJson).HasMaxLength(2048);
            b.Property(x => x.IsEnabled).IsRequired();
            b.Property(x => x.LastConnectionError).HasMaxLength(1024);

            // sufi-chain#384 slice 6b: who the server's credential belongs to. Stored as int so the
            // TenantLevel=0 default matches every pre-existing row without a data fix.
            b.Property(x => x.BindingMode).IsRequired().HasDefaultValue(MCPBindingMode.TenantLevel);

            b.HasIndex(x => new { x.TenantId, x.Key })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.IsEnabled);
        });

        builder.Entity<RagIndexingState>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "RagIndexingStates", SufiAIDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.WorkspaceName).IsRequired().HasMaxLength(128);
            b.Property(x => x.SourceName).IsRequired().HasMaxLength(256);
            b.Property(x => x.TotalDocuments).IsRequired();
            b.Property(x => x.IndexedDocuments).IsRequired();
            b.Property(x => x.IsIndexing).IsRequired();
            b.Property(x => x.ErrorMessage).HasMaxLength(2048);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.WorkspaceName, x.SourceName }).IsUnique();
        });

        builder.Entity<McpToolCallAuditLog>(b =>
        {
            b.ToTable(SufiAIDbProperties.DbTablePrefix + "McpToolCallAuditLogs", SufiAIDbProperties.DbSchema);

            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.ToolName).IsRequired().HasMaxLength(McpToolCallAuditLog.ToolNameMaxLength);
            b.Property(x => x.ToolType).IsRequired();
            b.Property(x => x.IsReadOnly).IsRequired();
            b.Property(x => x.SessionId).HasMaxLength(McpToolCallAuditLog.SessionIdMaxLength);
            b.Property(x => x.ArgumentsSummary).HasMaxLength(McpToolCallAuditLog.ArgumentsSummaryMaxLength);
            b.Property(x => x.Decision).IsRequired();
            b.Property(x => x.DecisionReason).HasMaxLength(McpToolCallAuditLog.DecisionReasonMaxLength);
            b.Property(x => x.ResultStatus).IsRequired();
            b.Property(x => x.DurationMs).IsRequired();
            b.Property(x => x.CorrelationId).HasMaxLength(McpToolCallAuditLog.CorrelationIdMaxLength);

            b.HasIndex(x => new { x.TenantId, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.ToolName, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.UserId, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.Decision, x.CreationTime });
            b.HasIndex(x => x.UserId);
        });
    }
}
