using MongoDB.Bson;
using MongoDB.Driver;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Notifications;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Budgets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sprints;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Links;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.WorkLogs;
using Volo.Abp;
using Volo.Abp.MongoDB;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB;

public static class TicketingMongoDbContextExtensions
{
    public static void ConfigureTicketing(this IMongoModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Ticket>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "Tickets";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_Ticket_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("Number"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_Ticket_TenantId_Number",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("WorkflowStatusId"),
                        new CreateIndexOptions { Name = "IX_Ticket_TenantId_ProjectId_WorkflowStatusId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("ProjectId")
                            .Ascending("WorkflowStatusId")
                            .Ascending("BoardRank"),
                        new CreateIndexOptions { Name = "IX_Ticket_TenantId_ProjectId_WorkflowStatusId_BoardRank", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("Priority"),
                        new CreateIndexOptions { Name = "IX_Ticket_Priority", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("OrganizationUnitId"),
                        new CreateIndexOptions { Name = "IX_Ticket_OrganizationUnitId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("WorkQueueId"),
                        new CreateIndexOptions { Name = "IX_Ticket_WorkQueueId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("AssignedAgentId"),
                        new CreateIndexOptions { Name = "IX_Ticket_AssignedAgentId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_Ticket_ProjectId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("CategoryId"),
                        new CreateIndexOptions { Name = "IX_Ticket_CategoryId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("PrimaryChatSessionId"),
                        new CreateIndexOptions { Name = "IX_Ticket_PrimaryChatSessionId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("SlaStatus"),
                        new CreateIndexOptions { Name = "IX_Ticket_SlaStatus", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("WorkflowStatusId")
                            .Ascending("ResponseDueAt")
                            .Ascending("ResolutionDueAt"),
                        new CreateIndexOptions { Name = "IX_Ticket_WorkflowStatusId_ResponseDueAt_ResolutionDueAt", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("IssueTypeId"),
                        new CreateIndexOptions { Name = "IX_Ticket_IssueTypeId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ParentTicketId"),
                        new CreateIndexOptions { Name = "IX_Ticket_ParentTicketId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("SprintId"),
                        new CreateIndexOptions { Name = "IX_Ticket_SprintId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("ProjectId")
                            .Ascending("SprintId"),
                        new CreateIndexOptions { Name = "IX_Ticket_TenantId_ProjectId_SprintId", Background = true }));
            });
        });

        builder.Entity<TicketComment>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "Comments";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TicketId"),
                        new CreateIndexOptions { Name = "IX_TicketComment_TicketId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TicketId")
                            .Ascending("CreationTime"),
                        new CreateIndexOptions { Name = "IX_TicketComment_TicketId_CreationTime", Background = true }));
            });
        });

        builder.Entity<TicketCommentAttachment>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "CommentAttachments";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("CommentId"),
                        new CreateIndexOptions { Name = "IX_TicketCommentAttachment_CommentId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("CommentId")
                            .Ascending("_id"),
                        new CreateIndexOptions { Name = "IX_TicketCommentAttachment_CommentId_Id", Background = true, Unique = true }));
            });
        });

        builder.Entity<TicketEvent>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "Events";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_TicketEvent_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TicketId"),
                        new CreateIndexOptions { Name = "IX_TicketEvent_TicketId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TicketId")
                            .Ascending("OccurredAt"),
                        new CreateIndexOptions { Name = "IX_TicketEvent_TicketId_OccurredAt", Background = true }));
            });
        });

        builder.Entity<TicketFinanceEventReceipt>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "FinanceEventReceipts";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantScope")
                        .Ascending("Consumer")
                        .Ascending("EventId"),
                    new CreateIndexOptions
                    {
                        Name = "IX_TicketFinanceEventReceipt_TenantScope_Consumer_EventId",
                        Background = true,
                        Unique = true
                    }));
            });
        });

        builder.Entity<TicketWorkflow>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkflows";
        });

        builder.Entity<TicketNumberSequence>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "NumberSequences";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_TicketNumberSequence_TenantId", Background = true, Unique = true }));
            });
        });

        builder.Entity<ProjectTicketNumberSequence>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "ProjectNumberSequences";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_ProjectTicketNumberSequence_ProjectId", Background = true, Unique = true }));
            });
        });

        builder.Entity<SlaPolicy>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "SlaPolicies";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_SlaPolicy_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_SlaPolicy_ProjectId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("CategoryId"),
                        new CreateIndexOptions { Name = "IX_SlaPolicy_CategoryId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("IsActive"),
                        new CreateIndexOptions { Name = "IX_SlaPolicy_IsActive", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("IsActive")
                            .Ascending("ProjectId")
                            .Ascending("CategoryId"),
                        new CreateIndexOptions { Name = "IX_SlaPolicy_TenantId_IsActive_ProjectId_CategoryId", Background = true }));
            });
        });

        builder.Entity<SlaTarget>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "SlaTargets";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("SlaPolicyId"),
                        new CreateIndexOptions { Name = "IX_SlaTarget_SlaPolicyId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("SlaPolicyId")
                            .Ascending("Priority"),
                        new CreateIndexOptions { Name = "IX_SlaTarget_SlaPolicyId_Priority", Background = true, Unique = true }));
            });
        });

        builder.Entity<RoutingRule>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "RoutingRules";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_RoutingRule_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("IsActive"),
                        new CreateIndexOptions { Name = "IX_RoutingRule_IsActive", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("IsActive")
                            .Ascending("Order"),
                        new CreateIndexOptions { Name = "IX_RoutingRule_TenantId_IsActive_Order", Background = true }));
            });
        });

        builder.Entity<WorkQueue>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "WorkQueues";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_WorkQueue_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("OrganizationUnitId"),
                        new CreateIndexOptions { Name = "IX_WorkQueue_OrganizationUnitId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("IsActive"),
                        new CreateIndexOptions { Name = "IX_WorkQueue_IsActive", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("OrganizationUnitId")
                            .Ascending("IsActive"),
                        new CreateIndexOptions { Name = "IX_WorkQueue_TenantId_OrganizationUnitId_IsActive", Background = true }));
            });
        });

        builder.Entity<PriorityRule>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "PriorityRules";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_PriorityRule_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("IsActive"),
                        new CreateIndexOptions { Name = "IX_PriorityRule_IsActive", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("IsActive")
                            .Ascending("Order"),
                        new CreateIndexOptions { Name = "IX_PriorityRule_TenantId_IsActive_Order", Background = true }));
            });
        });

        builder.Entity<AgentStatus>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "AgentStatuses";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_AgentStatus_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("UserId"),
                        new CreateIndexOptions { Name = "IX_AgentStatus_TenantId_UserId", Background = true, Unique = true }));
            });
        });

        builder.Entity<AgentCapacity>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "AgentCapacities";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_AgentCapacity_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("UserId"),
                        new CreateIndexOptions { Name = "IX_AgentCapacity_TenantId_UserId", Background = true, Unique = true }));
            });
        });

        builder.Entity<NotificationPreference>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "NotificationPreferences";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId"),
                        new CreateIndexOptions { Name = "IX_NotificationPreference_TenantId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_NotificationPreference_ProjectId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("ProjectId")
                            .Ascending("EventName"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_NotificationPreference_TenantId_ProjectId_EventName",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });

        builder.Entity<TicketIntakeProfile>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeProfiles";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketIntakeProfile_TenantId_ProjectId",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketIntakeCategory>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeCategories";
        });

        builder.Entity<TicketIntakeFormBinding>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeFormBindings";
        });

        builder.Entity<TicketIntakeDraft>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "IntakeDrafts";
        });

        builder.Entity<ProjectBudget>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "ProjectBudgets";
        });

        builder.Entity<BudgetWorkLogBlockSetting>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "BudgetWorkLogBlocks";
        });

        builder.Entity<RoleHourlyCostRate>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "RoleHourlyCostRates";
        });

        builder.Entity<PersonHourlyCostRate>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "PersonHourlyCostRates";
        });

        builder.Entity<BudgetManualCostLine>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "BudgetManualCostLines";
        });

        builder.Entity<TicketAutomationRule>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationRules";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("IsEnabled")
                        .Ascending("Trigger")
                        .Ascending("SortOrder"),
                    new CreateIndexOptions { Name = "IX_TicketAutomationRule_Tenant_Enabled_Trigger", Background = true }));
            });
        });

        builder.Entity<TicketAutomationRuleRun>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketAutomationRuleRuns";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("RuleId")
                        .Descending("StartedAt"),
                    new CreateIndexOptions { Name = "IX_TicketAutomationRuleRun_Tenant_Rule_Started", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("TicketId"),
                    new CreateIndexOptions { Name = "IX_TicketAutomationRuleRun_Tenant_Ticket", Background = true }));
            });
        });

        builder.Entity<TicketBoard>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoards";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId"),
                        new CreateIndexOptions { Name = "IX_TicketBoard_TenantId_ProjectId", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("ProjectId")
                            .Ascending("IsDefault"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_TicketBoard_TenantId_ProjectId_IsDefault",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.And(
                                Builders<BsonDocument>.Filter.Eq("IsDefault", true),
                                Builders<BsonDocument>.Filter.Eq("IsDeleted", false))
                        }));
            });
        });

        builder.Entity<TicketSavedFilter>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSavedFilters";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("OwnerUserId"),
                    new CreateIndexOptions { Name = "IX_TicketSavedFilter_TenantId_OwnerUserId", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("IsShared"),
                    new CreateIndexOptions { Name = "IX_TicketSavedFilter_TenantId_ProjectId_IsShared", Background = true }));
            });
        });

        builder.Entity<TicketWatcher>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWatchers";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TicketId").Ascending("UserId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketWatcher_TenantId_TicketId_UserId",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketStatusHistory>(b =>
        {
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("TicketId")
                            .Descending("At"),
                        new CreateIndexOptions { Name = "IX_TicketStatusHistory_TenantId_TicketId_At", Background = true }));
            });
        });

        builder.Entity<TicketIssueType>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueTypes";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("ProjectId").Ascending("Key"),
                        new CreateIndexOptions<BsonDocument>
                        {
                            Name = "IX_TicketIssueType_ProjectId_Key",
                            Background = true,
                            Unique = true,
                            PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                        }));
            });
        });

        builder.Entity<TicketCustomFieldIndex>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketCustomFieldIndex";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TicketId").Ascending("FieldKey").Ascending("ValueOrdinal"),
                        new CreateIndexOptions { Name = "IX_TicketCustomFieldIndex_Ticket_Field_Ordinal", Background = true, Unique = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("FieldKey").Ascending("TextValue"),
                        new CreateIndexOptions { Name = "IX_TicketCustomFieldIndex_Field_Text", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("FieldKey").Ascending("NumericValue"),
                        new CreateIndexOptions { Name = "IX_TicketCustomFieldIndex_Field_Numeric", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("FieldKey").Ascending("DateValue"),
                        new CreateIndexOptions { Name = "IX_TicketCustomFieldIndex_Field_Date", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("FieldKey").Ascending("GuidValue"),
                        new CreateIndexOptions { Name = "IX_TicketCustomFieldIndex_Field_Guid", Background = true }));
            });
        });

        builder.Entity<TicketSprint>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSprints";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("TenantId")
                            .Ascending("ProjectId")
                            .Ascending("State"),
                        new CreateIndexOptions { Name = "IX_TicketSprint_TenantId_ProjectId_State", Background = true }));
            });
        });

        builder.Entity<TicketSprintScopeChange>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketSprintScopeChanges";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys
                            .Ascending("SprintId")
                            .Ascending("OccurredAt"),
                        new CreateIndexOptions { Name = "IX_TicketSprintScopeChange_SprintId_OccurredAt", Background = true }));

                indexes.CreateOne(
                    new CreateIndexModel<BsonDocument>(
                        Builders<BsonDocument>.IndexKeys.Ascending("TicketId"),
                        new CreateIndexOptions { Name = "IX_TicketSprintScopeChange_TicketId", Background = true }));
            });
        });

        builder.Entity<TicketWorkLog>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketWorkLogs";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TicketId").Ascending("WorkDate"),
                    new CreateIndexOptions { Name = "IX_TicketWorkLog_TenantId_TicketId_WorkDate", Background = true }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("UserId").Ascending("WorkDate"),
                    new CreateIndexOptions { Name = "IX_TicketWorkLog_TenantId_UserId_WorkDate", Background = true }));
            });
        });

        builder.Entity<TicketVersion>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketVersions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("Name"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketVersion_TenantId_ProjectId_Name",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("ReleaseDate"),
                    new CreateIndexOptions { Name = "IX_TicketVersion_TenantId_ProjectId_ReleaseDate", Background = true }));
            });
        });

        builder.Entity<TicketComponent>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketComponents";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId").Ascending("Name"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketComponent_TenantId_ProjectId_Name",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketFixVersion>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketFixVersions";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TicketId").Ascending("VersionId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketFixVersion_TenantId_TicketId_VersionId",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketComponentLink>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketComponentLinks";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TicketId").Ascending("ComponentId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketComponentLink_TenantId_TicketId_ComponentId",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketBoardCardLayout>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketBoardCardLayouts";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("BoardId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketBoardCardLayout_TenantId_BoardId",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("ProjectId"),
                    new CreateIndexOptions { Name = "IX_TicketBoardCardLayout_TenantId_ProjectId", Background = true }));
            });
        });

        builder.Entity<TicketIssueLinkType>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueLinkTypes";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("Key"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketIssueLinkType_TenantId_Key",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
            });
        });

        builder.Entity<TicketIssueLink>(b =>
        {
            b.CollectionName = HelpDeskTicketingDbProperties.DbTablePrefix + "TicketIssueLinks";
            b.ConfigureIndexes(indexes =>
            {
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys
                        .Ascending("TenantId")
                        .Ascending("SourceTicketId")
                        .Ascending("TargetTicketId")
                        .Ascending("LinkTypeId"),
                    new CreateIndexOptions<BsonDocument>
                    {
                        Name = "IX_TicketIssueLink_TenantId_Source_Target_Type",
                        Background = true,
                        Unique = true,
                        PartialFilterExpression = Builders<BsonDocument>.Filter.Eq("IsDeleted", false)
                    }));
                indexes.CreateOne(new CreateIndexModel<BsonDocument>(
                    Builders<BsonDocument>.IndexKeys.Ascending("TenantId").Ascending("TargetTicketId"),
                    new CreateIndexOptions { Name = "IX_TicketIssueLink_TenantId_TargetTicketId", Background = true }));
            });
        });
    }
}
