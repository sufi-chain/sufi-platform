using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.WorkLogs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;

public static class TicketingDbContextModelCreatingExtensions
{
    public static void ConfigureTicketing(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Ticket>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "Tickets", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Number).IsRequired().HasMaxLength(TicketingConsts.MaxTicketNumberLength);
            b.Property(x => x.Subject).IsRequired().HasMaxLength(TicketingConsts.MaxSubjectLength);
            b.Property(x => x.Description).IsRequired().HasMaxLength(TicketingConsts.MaxDescriptionLength);
            b.Property(x => x.RequesterContact).HasMaxLength(TicketingConsts.MaxSubjectLength);
            b.Property(x => x.IntakeAnswersJson).HasMaxLength(TicketingConsts.MaxIntakeAnswersJsonLength);
            b.Property(x => x.WorkflowStatusId).IsRequired();
            b.Property(x => x.StoryPoints).HasPrecision(9, 2);
            b.Property(x => x.OriginalEstimateMinutes);
            b.Property(x => x.Priority).IsRequired();
            b.Property(x => x.ChannelOrigin).IsRequired();
            b.Property(x => x.SlaStatus).IsRequired();
            b.Property(x => x.TimeSpentMinutes).IsRequired().HasDefaultValue(0);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.Property(x => x.BoardRank).HasMaxLength(TicketingConsts.MaxBoardRankLength);
            b.Property(x => x.LabelNames);
            b.Property(x => x.PaymentState).HasMaxLength(32);
            b.Property(x => x.PaymentExternalReference).HasMaxLength(TicketingConsts.MaxSubjectLength);
            b.Property(x => x.PaymentCurrencyCode).HasMaxLength(8);
            b.Property(x => x.DeferredPaidReference).HasMaxLength(TicketingConsts.MaxSubjectLength);
            b.Property(x => x.DeferredPaidCurrency).HasMaxLength(8);
            b.Property(x => x.DeferredPaidAmount).HasPrecision(28, 12);
            b.Property(x => x.DeferredRefundsJson);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.WorkflowStatusId });
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.WorkflowStatusId, x.BoardRank });
            b.HasIndex(x => x.Priority);
            b.HasIndex(x => x.OrganizationUnitId);
            b.HasIndex(x => x.WorkQueueId);
            b.HasIndex(x => x.AssignedAgentId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.SprintId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.SprintId });
            b.HasIndex(x => x.CategoryId);
            b.HasIndex(x => x.IntakeOrganizationUnitId);
            b.HasIndex(x => x.IntakeFormRecordId);
            b.HasIndex(x => x.PrimaryChatSessionId);
            b.HasIndex(x => x.SlaStatus);
            b.HasIndex(x => new { x.WorkflowStatusId, x.ResponseDueAt, x.ResolutionDueAt });
            b.HasIndex(x => x.IssueTypeId);
            b.HasIndex(x => x.ParentTicketId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.IssueTypeId });

            b.HasMany(x => x.Comments)
                .WithOne()
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasMany(x => x.Events)
                .WithOne()
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketFinanceEventReceipt>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "FinanceEventReceipts", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Consumer).IsRequired().HasMaxLength(128);
            b.Property(x => x.TenantScope).IsRequired();
            b.HasIndex(x => new { x.TenantScope, x.Consumer, x.EventId }).IsUnique();
        });

        builder.Entity<TicketComment>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "Comments", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TicketId).IsRequired();
            b.Property(x => x.SenderKind).IsRequired();
            b.Property(x => x.Body).IsRequired().HasMaxLength(TicketingConsts.MaxCommentBodyLength);

            b.HasIndex(x => x.TicketId);
            b.HasIndex(x => new { x.TicketId, x.CreationTime });

            b.HasMany(x => x.Attachments)
                .WithOne()
                .HasForeignKey(x => x.CommentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketCommentAttachment>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "CommentAttachments", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName(nameof(TicketCommentAttachment.FileId));
            b.Property(x => x.CommentId).IsRequired();
            b.Property(x => x.FileName).IsRequired().HasMaxLength(TicketingConsts.MaxAttachmentFileNameLength);
            b.Property(x => x.MimeType).IsRequired().HasMaxLength(TicketingConsts.MaxAttachmentMimeTypeLength);

            b.HasIndex(x => x.CommentId);
            b.HasIndex(x => new { x.CommentId, x.Id }).IsUnique();
        });

        builder.Entity<TicketEvent>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "Events", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TicketId).IsRequired();
            b.Property(x => x.EventType).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.Property(x => x.FromStatusId);
            b.Property(x => x.ToStatusId);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.TicketId);
            b.HasIndex(x => new { x.TicketId, x.OccurredAt });
        });

        builder.Entity<TicketNumberSequence>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "NumberSequences", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.LastNumber).IsRequired();
            b.HasIndex(x => x.TenantId).IsUnique();
        });

        builder.Entity<ProjectTicketNumberSequence>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "ProjectNumberSequences", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.LastNumber).IsRequired();
            b.HasIndex(x => x.ProjectId).IsUnique();
        });

        builder.Entity<SlaPolicy>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "SlaPolicies", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxSlaPolicyNameLength);
            b.Property(x => x.CalendarId).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.CategoryId);
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.ProjectId, x.CategoryId });

            b.HasMany(x => x.Targets)
                .WithOne()
                .HasForeignKey(x => x.SlaPolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SlaTarget>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "SlaTargets", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.SlaPolicyId).IsRequired();
            b.Property(x => x.Priority).IsRequired();

            b.HasIndex(x => x.SlaPolicyId);
            b.HasIndex(x => new { x.SlaPolicyId, x.Priority }).IsUnique();
        });

        builder.Entity<RoutingRule>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "RoutingRules", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxRoutingRuleNameLength);
            b.Property(x => x.OrganizationUnitId).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.Order });
        });

        builder.Entity<WorkQueue>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "WorkQueues", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxWorkQueueNameLength);
            b.Property(x => x.OrganizationUnitId).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.OrganizationUnitId);
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => new { x.TenantId, x.OrganizationUnitId, x.IsActive });
        });

        builder.Entity<PriorityRule>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "PriorityRules", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxPriorityRuleNameLength);
            b.Property(x => x.Condition).IsRequired();
            b.Property(x => x.ResultPriority).IsRequired();
            b.Property(x => x.MatchValue).HasMaxLength(TicketingConsts.MaxPriorityKeywordLength);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.IsActive);
            b.HasIndex(x => new { x.TenantId, x.IsActive, x.Order });
        });

        builder.Entity<AgentStatus>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "AgentStatuses", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.LastHeartbeatAt).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        });

        builder.Entity<AgentCapacity>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "AgentCapacities", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.MaxOpenTickets).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        });

        builder.Entity<NotificationPreference>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "NotificationPreferences", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.EventName).IsRequired().HasMaxLength(TicketingConsts.MaxNotificationEventNameLength);
            b.Property(x => x.Channels).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.EventName }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketIntakeProfile>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeProfiles", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.SelectedOrganizationUnitIds).HasMaxLength(TicketingConsts.MaxIntakeSelectedOrganizationUnitsLength);
            b.HasIndex(x => new { x.TenantId, x.ProjectId }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketIntakeCategory>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeCategories", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(TicketingConsts.MaxIntakeCategoryNameLength);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.SortOrder });
            b.HasIndex(x => x.OrganizationUnitId);
        });

        builder.Entity<TicketIntakeFormBinding>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeFormBindings", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.SortOrder });
            b.HasIndex(x => x.FormDefinitionId);
        });

        builder.Entity<TicketIntakeDraft>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeDrafts", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.AnonymousVisitorId).HasMaxLength(TicketingConsts.MaxIntakeVisitorIdLength);
            b.Property(x => x.StateJson).HasMaxLength(TicketingConsts.MaxIntakeAnswersJsonLength);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.OwnerUserId);
            b.HasIndex(x => x.AnonymousVisitorId);
            b.HasIndex(x => x.BoundChatSessionId);
        });

        builder.Entity<TicketWorkflow>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkflows", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxWorkflowNameLength);
            b.Property(x => x.TemplateKind).IsRequired();
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.TemplateKind });
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.IsDefault });
            b.HasMany(x => x.Statuses).WithOne().HasForeignKey(x => x.WorkflowId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Transitions).WithOne().HasForeignKey(x => x.WorkflowId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketWorkflowStatus>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkflowStatuses", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Key).IsRequired().HasMaxLength(TicketingConsts.MaxWorkflowStatusKeyLength);
            b.Property(x => x.Color).IsRequired().HasMaxLength(TicketingConsts.MaxWorkflowColorLength);
            b.Property(x => x.Category).IsRequired();
            b.HasIndex(x => x.WorkflowId);
            b.HasIndex(x => new { x.WorkflowId, x.Key }).IsUnique().HasFilter("[IsDeleted] = 0");
            ConfigureLocalized(b.OwnsOne(x => x.Name), "Name");
            ConfigureLocalized(b.OwnsOne(x => x.PortalLabel), "Portal");
        });

        builder.Entity<TicketWorkflowTransition>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkflowTransitions", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxWorkflowTransitionNameLength);
            b.Property(x => x.RequiredPermission).HasMaxLength(TicketingConsts.MaxWorkflowTransitionNameLength);
            b.Property(x => x.RequireComment).IsRequired();
            b.HasIndex(x => x.FormDefinitionId);
            b.HasIndex(x => x.WorkflowId);
            b.HasIndex(x => new { x.WorkflowId, x.FromStatusId, x.ToStatusId });
        });

        builder.Entity<TicketStatusHistory>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketStatusHistory", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.At).IsRequired();
            b.HasIndex(x => x.TicketId);
            b.HasIndex(x => new { x.TenantId, x.TicketId, x.At });
        });

        builder.Entity<ProjectBudget>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "ProjectBudgets", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.MoneyAmount).HasPrecision(19, 4);
            b.Property(x => x.HourAmount).HasPrecision(19, 4);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.EpicTicketId });
            b.HasIndex(x => x.ProjectId);
        });

        builder.Entity<BudgetWorkLogBlockSetting>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "BudgetWorkLogBlocks", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.BoardId });
        });

        builder.Entity<RoleHourlyCostRate>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "RoleHourlyCostRates", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.HourlyAmount).HasPrecision(19, 4);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.RoleId });
        });

        builder.Entity<PersonHourlyCostRate>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "PersonHourlyCostRates", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.HourlyAmount).HasPrecision(19, 4);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.UserId });
        });

        builder.Entity<BudgetManualCostLine>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "BudgetManualCostLines", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Amount).HasPrecision(19, 4);
            b.Property(x => x.Description).IsRequired().HasMaxLength(TicketingConsts.MaxManualCostDescriptionLength);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.CostDate });
        });

        builder.Entity<TicketAutomationRule>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationRules", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxAutomationRuleNameLength);
            b.Property(x => x.Description).HasMaxLength(TicketingConsts.MaxAutomationRuleDescriptionLength);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.IsEnabled, x.Trigger, x.SortOrder });
            b.HasMany(x => x.Conditions)
                .WithOne()
                .HasForeignKey(x => x.RuleId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Actions)
                .WithOne()
                .HasForeignKey(x => x.RuleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketAutomationCondition>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationConditions", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.RuleId).IsRequired();
            b.Property(x => x.Value).HasMaxLength(TicketingConsts.MaxAutomationMatchValueLength);
            b.HasIndex(x => x.RuleId);
        });

        builder.Entity<TicketAutomationAction>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationActions", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.RuleId).IsRequired();
            b.Property(x => x.CommentBody).HasMaxLength(TicketingConsts.MaxCommentBodyLength);
            b.Property(x => x.SetFieldValue).HasMaxLength(TicketingConsts.MaxAutomationMatchValueLength);
            b.Property(x => x.NotifyMessage).HasMaxLength(TicketingConsts.MaxAutomationNotifyMessageLength);
            b.HasIndex(x => x.RuleId);
        });

        builder.Entity<TicketAutomationRuleRun>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationRuleRuns", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Message).HasMaxLength(TicketingConsts.MaxDescriptionLength);
            b.HasIndex(x => new { x.TenantId, x.RuleId, x.StartedAt });
            b.HasIndex(x => new { x.TenantId, x.TicketId });
        });

        builder.Entity<TicketIssueType>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueTypes", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Key).IsRequired().HasMaxLength(TicketingConsts.MaxIssueTypeKeyLength);
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxIssueTypeNameLength);
            b.Property(x => x.Description).HasMaxLength(TicketingConsts.MaxIssueTypeDescriptionLength);
            b.Property(x => x.Icon).HasMaxLength(TicketingConsts.MaxIssueTypeIconLength);
            b.Property(x => x.Color).HasMaxLength(TicketingConsts.MaxWorkflowColorLength);
            b.Property(x => x.CustomFieldFormKey).HasMaxLength(TicketingConsts.MaxCustomFieldKeyLength);
            b.Property(x => x.Level).IsRequired();
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => new { x.ProjectId, x.Key }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.DefaultWorkflowId);
        });

        builder.Entity<TicketCustomFieldIndex>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketCustomFieldIndex", HelpDeskTicketingDbProperties.DbSchema);
            b.Property(x => x.FieldKey).IsRequired().HasMaxLength(TicketingConsts.MaxCustomFieldKeyLength);
            b.Property(x => x.TextValue).HasMaxLength(TicketingConsts.MaxCustomFieldTextLength);
            b.Property(x => x.NumericValue).HasPrecision(18, 4);
            b.HasIndex(x => x.TicketId);
            b.HasIndex(x => new { x.TicketId, x.FieldKey, x.ValueOrdinal }).IsUnique();
            b.HasIndex(x => new { x.FieldKey, x.TextValue });
            b.HasIndex(x => new { x.FieldKey, x.NumericValue });
            b.HasIndex(x => new { x.FieldKey, x.DateValue });
            b.HasIndex(x => new { x.FieldKey, x.GuidValue });
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.FieldKey });
        });

        builder.Entity<TicketBoard>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoards", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxWorkflowNameLength);
            b.Property(x => x.Query).HasMaxLength(TicketingConsts.MaxBoardQueryLength);
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.Kind).IsRequired().HasDefaultValue(TicketBoardKind.Kanban);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId });
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.IsDefault })
                .IsUnique()
                .HasFilter("[IsDefault] = 1 AND [IsDeleted] = 0");
            b.HasMany(x => x.Columns).WithOne().HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketBoardColumn>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoardColumns", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.WorkflowStatusId).IsRequired();
            b.Property(x => x.Name).HasMaxLength(TicketingConsts.MaxWorkflowNameLength);
            b.Property(x => x.WipMode).IsRequired().HasDefaultValue(TicketBoardWipMode.Warn);
            b.HasIndex(x => x.BoardId);
            b.HasIndex(x => new { x.BoardId, x.WorkflowStatusId }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketSprint>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSprints", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxSprintNameLength);
            b.Property(x => x.Goal).HasMaxLength(TicketingConsts.MaxSprintGoalLength);
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.State).IsRequired();
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.State });
        });

        builder.Entity<TicketSprintScopeChange>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSprintScopeChanges", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.StoryPointsAfter).HasPrecision(9, 2);
            b.Property(x => x.Kind).IsRequired();
            b.Property(x => x.OccurredAt).IsRequired();
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.SprintId, x.OccurredAt });
            b.HasIndex(x => x.TicketId);
        });

        builder.Entity<TicketSavedFilter>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSavedFilters", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxSavedFilterNameLength);
            b.Property(x => x.Query).IsRequired().HasMaxLength(TicketingConsts.MaxSavedFilterQueryLength);
            b.Property(x => x.Keyword).HasMaxLength(TicketingConsts.MaxSavedFilterKeywordLength);
            b.Property(x => x.Number).HasMaxLength(TicketingConsts.MaxTicketNumberLength);
            b.HasIndex(x => new { x.TenantId, x.OwnerUserId });
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.IsShared });
        });

        builder.Entity<TicketWatcher>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWatchers", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.TenantId, x.TicketId, x.UserId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.UserId);
        });

        builder.Entity<TicketWorkLog>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkLogs", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TicketId).IsRequired();
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.WorkDate).IsRequired();
            b.Property(x => x.Minutes).IsRequired();
            b.Property(x => x.Note).HasMaxLength(TicketingConsts.MaxWorkLogNoteLength);
            b.HasIndex(x => new { x.TenantId, x.TicketId, x.WorkDate });
            b.HasIndex(x => new { x.TenantId, x.UserId, x.WorkDate });
        });

        builder.Entity<TicketVersion>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketVersions", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxVersionNameLength);
            b.Property(x => x.Description).HasMaxLength(TicketingConsts.MaxVersionDescriptionLength);
            b.Property(x => x.State).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.ReleaseDate });
        });

        builder.Entity<TicketComponent>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketComponents", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.Name).IsRequired().HasMaxLength(TicketingConsts.MaxComponentNameLength);
            b.Property(x => x.Description).HasMaxLength(TicketingConsts.MaxComponentDescriptionLength);
            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketFixVersion>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketFixVersions", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TicketId).IsRequired();
            b.Property(x => x.VersionId).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.TicketId, x.VersionId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.VersionId);
        });

        builder.Entity<TicketComponentLink>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketComponentLinks", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TicketId).IsRequired();
            b.Property(x => x.ComponentId).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.TicketId, x.ComponentId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.ComponentId);
        });

        builder.Entity<TicketBoardCardLayout>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoardCardLayouts", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.BoardId).IsRequired();
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(TicketingConsts.MaxCardLayoutNameLength);
            b.Property(x => x.Mode).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.BoardId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.ProjectId });
            b.HasMany(x => x.Fields).WithOne().HasForeignKey(x => x.LayoutId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TicketBoardCardField>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoardCardFields", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FieldKey).IsRequired().HasMaxLength(TicketingConsts.MaxCardFieldKeyLength);
            b.Property(x => x.Source).IsRequired();
            b.HasIndex(x => new { x.LayoutId, x.FieldKey }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketIssueLinkType>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueLinkTypes", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Key).IsRequired().HasMaxLength(TicketingConsts.MaxIssueLinkTypeKeyLength);
            b.Property(x => x.OutwardName).IsRequired().HasMaxLength(TicketingConsts.MaxIssueLinkTypeNameLength);
            b.Property(x => x.InwardName).IsRequired().HasMaxLength(TicketingConsts.MaxIssueLinkTypeNameLength);
            b.HasIndex(x => new { x.TenantId, x.Key }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<TicketIssueLink>(b =>
        {
            b.ToTable(HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueLinks", HelpDeskTicketingDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.LinkTypeId).IsRequired();
            b.Property(x => x.SourceTicketId).IsRequired();
            b.Property(x => x.TargetTicketId).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SourceTicketId, x.TargetTicketId, x.LinkTypeId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.TargetTicketId });
            b.HasIndex(x => x.LinkTypeId);
        });
    }

    private static void ConfigureLocalized(Microsoft.EntityFrameworkCore.Metadata.Builders.OwnedNavigationBuilder<TicketWorkflowStatus, TicketWorkflowLocalizedText> owned, string prefix)
    {
        owned.Property(x => x.LocalizationKey).HasMaxLength(TicketingConsts.MaxWorkflowLocalizationKeyLength).HasColumnName(prefix + "LocalizationKey");
        owned.Property(x => x.Fa).HasMaxLength(TicketingConsts.MaxWorkflowNameLength).HasColumnName(prefix + "Fa");
        owned.Property(x => x.En).HasMaxLength(TicketingConsts.MaxWorkflowNameLength).HasColumnName(prefix + "En");
        owned.Property(x => x.Ar).HasMaxLength(TicketingConsts.MaxWorkflowNameLength).HasColumnName(prefix + "Ar");
        owned.Property(x => x.Es).HasMaxLength(TicketingConsts.MaxWorkflowNameLength).HasColumnName(prefix + "Es");
    }
}
