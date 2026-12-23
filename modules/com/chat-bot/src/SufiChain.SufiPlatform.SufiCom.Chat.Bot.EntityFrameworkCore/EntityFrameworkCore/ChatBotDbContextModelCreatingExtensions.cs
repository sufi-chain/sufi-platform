using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.EntityFrameworkCore;

public static class ChatBotDbContextModelCreatingExtensions
{
    public static void ConfigureChatBot(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<BotDefinition>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "Definitions", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Name).IsRequired().HasMaxLength(ChatBotConsts.MaxNameLength);
            b.Property(x => x.Slug).IsRequired().HasMaxLength(ChatBotConsts.MaxSlugLength);
            b.Property(x => x.WelcomeMessage).HasMaxLength(ChatBotConsts.MaxMessageLength);
            b.Property(x => x.CompletionMessage).HasMaxLength(ChatBotConsts.MaxMessageLength);
            b.Property(x => x.DefaultConversationKind).IsRequired().HasMaxLength(ChatBotConsts.MaxKindLength);
            b.Property(x => x.DefaultAccessMode).IsRequired().HasMaxLength(ChatBotConsts.MaxKindLength);
            b.Property(x => x.PromptTemplateName).HasMaxLength(ChatBotConsts.MaxPromptTemplateNameLength);
            b.Property(x => x.PromptVariablesJson).HasMaxLength(ChatBotConsts.MaxPromptVariablesJsonLength);
            b.Property(x => x.AiWorkspaceName).HasMaxLength(ChatBotConsts.MaxWorkspaceNameLength);
            b.Property(x => x.HandoffMode).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.Slug }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.IsEnabled });
        });

        builder.Entity<BotIntakeStepOption>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "IntakeStepOptions", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.Value).IsRequired().HasMaxLength(ChatBotConsts.MaxOptionValueLength);
            b.Property(x => x.Label).IsRequired().HasMaxLength(ChatBotConsts.MaxOptionLabelLength);
            b.Property(x => x.NextStepKey).HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.HasIndex(x => new { x.TenantId, x.StepId, x.SortOrder });
        });

        builder.Entity<BotIntakeBranchRule>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "IntakeBranchRules", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.ConditionKind).IsRequired();
            b.Property(x => x.ConditionFieldKey).HasMaxLength(ChatBotConsts.MaxConditionFieldLength);
            b.Property(x => x.ConditionValue).HasMaxLength(ChatBotConsts.MaxConditionValueLength);
            b.Property(x => x.NextStepKey).HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.HasIndex(x => new { x.TenantId, x.StepId, x.SortOrder });
        });

        builder.Entity<BotIntakeStep>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "IntakeSteps", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.Key).IsRequired().HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.Property(x => x.StepType).IsRequired();
            b.Property(x => x.Presentation).IsRequired();
            b.Property(x => x.Prompt).IsRequired().HasMaxLength(ChatBotConsts.MaxPromptLength);
            b.Property(x => x.DefaultNextStepKey).HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.HasIndex(x => new { x.FlowId, x.Key }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.FlowId, x.SortOrder });
            b.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.StepId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.BranchRules).WithOne().HasForeignKey(x => x.StepId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Options).AutoInclude();
            b.Navigation(x => x.BranchRules).AutoInclude();
        });

        builder.Entity<BotIntakeFlow>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "IntakeFlows", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.Version).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.BotDefinitionId, x.Version }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.BotDefinitionId, x.IsPublished });
            b.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.FlowId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Steps).AutoInclude();
        });

        builder.Entity<BotChannelBinding>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "ChannelBindings", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.ChannelType).IsRequired();
            b.Property(x => x.Presentation).IsRequired();
            b.Property(x => x.BindingKey).IsRequired().HasMaxLength(ChatBotConsts.MaxBindingKeyLength);
            b.Property(x => x.ConnectorName).HasMaxLength(ChatBotConsts.MaxConnectorNameLength);
            b.Property(x => x.ExternalBotId).HasMaxLength(ChatBotConsts.MaxExternalBotIdLength);
            b.Property(x => x.EncryptedSecretsBlob).HasMaxLength(ChatBotConsts.MaxSecretLength);
            b.HasIndex(x => new { x.TenantId, x.BindingKey }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.ExternalBotId });
            b.HasIndex(x => new { x.TenantId, x.BotDefinitionId });
        });

        builder.Entity<BotSessionPathStep>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "SessionPathSteps", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.StepKey).IsRequired().HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.Property(x => x.EnteredAt).IsRequired();
            b.Property(x => x.Outcome).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SessionStateId, x.Sequence });
        });

        builder.Entity<BotSessionAnswer>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "SessionAnswers", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.StepKey).IsRequired().HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.Property(x => x.AnswerText).HasMaxLength(ChatBotConsts.MaxAnswerLength);
            b.Property(x => x.SelectedOptionValue).HasMaxLength(ChatBotConsts.MaxOptionValueLength);
            b.Property(x => x.AnsweredAt).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.SessionStateId, x.Sequence });
            b.HasIndex(x => x.QuestionMessageId);
        });

        builder.Entity<BotSessionState>(b =>
        {
            b.ToTable(ChatBotDbProperties.DbTablePrefix + "SessionStates", ChatBotDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.CurrentStepKey).HasMaxLength(ChatBotConsts.MaxStepKeyLength);
            b.Property(x => x.AnonymousVisitorId).HasMaxLength(ChatBotConsts.MaxAnonymousVisitorIdLength);
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.ChannelType).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.ChatSessionId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.BotDefinitionId, x.Status });
            b.HasMany(x => x.Path).WithOne().HasForeignKey(x => x.SessionStateId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.SessionStateId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Path).AutoInclude();
            b.Navigation(x => x.Answers).AutoInclude();
        });
    }
}
