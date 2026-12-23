using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SufiChain.SufiPlatform.SufiCom.Chat.ConversationLinks;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Participants;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;

public static class ChatDbContextModelCreatingExtensions
{
    public static void ConfigureSufiComChat(this ModelBuilder builder, string? databaseProvider = null)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ChatSession>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "Sessions", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();

            b.Property(x => x.Title).HasMaxLength(ChatConsts.MaxTitleLength);
            b.Property(x => x.AccessMode).IsRequired();
            b.Property(x => x.ConversationKind).IsRequired();
            b.Property(x => x.ChannelOrigin).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.FormRecordId });
            b.HasIndex(x => new { x.TenantId, x.ChannelId });
            b.HasIndex(x => new { x.TenantId, x.QueueId });
            b.HasIndex(x => new { x.TenantId, x.ContactId });
            b.HasIndex(x => new { x.TenantId, x.Status, x.LastMessageTime });
            b.HasIndex(x => new { x.TenantId, x.AccessMode, x.LastMessageTime });
            b.HasIndex(x => x.LastMessageTime);
        });

        builder.Entity<ChatMessage>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "Messages", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();

            b.Property(x => x.SessionId).IsRequired();
            b.Property(x => x.Body).IsRequired().HasMaxLength(ChatConsts.MaxMessageBodyLength);
            b.Property(x => x.SenderKind).IsRequired();
            b.Property(x => x.AnonymousVisitorId).HasMaxLength(ChatConsts.MaxAnonymousVisitorIdLength);
            b.Property(x => x.IsInternal).IsRequired();
            b.Property(x => x.AssistantPartIndex).IsRequired();
            b.Property(x => x.AttachmentFileIds)
                .HasConversion(
                    value => string.Join(',', value),
                    value => value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList())
                .Metadata.SetValueComparer(new ValueComparer<List<Guid>>(
                    (left, right) => left!.SequenceEqual(right!),
                    value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
                    value => value.ToList()));

            b.Property(x => x.AttachmentFileIds)
                .HasMaxLength(4000);

            b.HasIndex(x => new { x.SessionId, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.SessionId, x.CreationTime });
            b.HasIndex(x => new { x.AssistantOperationId, x.AssistantPartIndex })
                .IsUnique()
                .HasFilter(AssistantOperationIndexFilter(databaseProvider));
        });

        builder.Entity<ChatQuestionCardReply>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "QuestionCardReplies", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();
            b.Property(x => x.Value).IsRequired().HasMaxLength(ChatConsts.MaxQuestionCardReplyValueLength);
            b.Property(x => x.Label).IsRequired().HasMaxLength(ChatConsts.MaxQuestionCardReplyLabelLength);
            b.HasIndex(x => new { x.TenantId, x.QuestionCardId, x.SortOrder });
        });

        builder.Entity<ChatQuestionCard>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "QuestionCards", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.MessageId).IsRequired();
            b.Property(x => x.SessionId).IsRequired();
            b.Property(x => x.Question).IsRequired().HasMaxLength(ChatConsts.MaxQuestionCardQuestionLength);
            b.Property(x => x.AnswerText).HasMaxLength(ChatConsts.MaxQuestionCardAnswerLength);
            b.Property(x => x.SelectedReplyValue).HasMaxLength(ChatConsts.MaxQuestionCardReplyValueLength);
            b.HasIndex(x => new { x.TenantId, x.MessageId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.TenantId, x.SessionId, x.CreationTime });
            b.HasMany(x => x.Replies).WithOne().HasForeignKey(x => x.QuestionCardId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Replies).AutoInclude();
        });

        builder.Entity<ChatParticipant>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "Participants", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.SessionId).IsRequired();
            b.Property(x => x.AnonymousVisitorId).HasMaxLength(ChatConsts.MaxAnonymousVisitorIdLength);
            b.Property(x => x.ParticipantKind).IsRequired();
            b.Property(x => x.DisplayName).HasMaxLength(ChatConsts.MaxDisplayNameLength);
            b.Property(x => x.JoinedAt).IsRequired();

            b.HasIndex(x => new { x.TenantId, x.SessionId, x.UserId });
            b.HasIndex(x => new { x.TenantId, x.SessionId, x.AnonymousVisitorId });
            b.HasIndex(x => new { x.TenantId, x.UserId, x.LeftAt });
        });

        builder.Entity<ConversationLink>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "ConversationLinks", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.SessionId).IsRequired();
            b.Property(x => x.LinkedEntityType).IsRequired().HasMaxLength(ChatConsts.MaxLinkedEntityTypeLength);
            b.Property(x => x.LinkedEntityId).IsRequired().HasMaxLength(ChatConsts.MaxLinkedEntityIdLength);
            b.Property(x => x.LinkRole).HasMaxLength(ChatConsts.MaxLinkRoleLength);

            b.HasIndex(x => x.SessionId);
            b.HasIndex(x => new { x.LinkedEntityType, x.LinkedEntityId });
            b.HasIndex(x => new { x.TenantId, x.LinkedEntityType, x.LinkedEntityId });
        });

        builder.Entity<ChatUsageCounter>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "UsageDailyAggregates", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureMultiTenant();

            b.Property(x => x.CounterKey).IsRequired().HasMaxLength(ChatConsts.MaxUsageCounterKeyLength);
            b.Property(x => x.Period).IsRequired();
            b.Property(x => x.PeriodStart).IsRequired();
            b.Property(x => x.PeriodEnd).IsRequired();
            b.Property(x => x.Count).IsRequired();
            b.Property(x => x.TokenCount).IsRequired();

            b.HasIndex(x => new { x.TenantId, x.CounterKey, x.Period, x.PeriodStart }).IsUnique();
            // SQL Server drops null TenantId rows from the index above. Host usage needs its own unique key.
            b.HasIndex(x => new { x.CounterKey, x.Period, x.PeriodStart })
                .IsUnique()
                .HasDatabaseName("IX_SufiCom.Chat.UsageDailyAggregates_HostCounter")
                .HasFilter(HostUsageCounterFilter(databaseProvider));
            b.HasIndex(x => new { x.TenantId, x.PeriodStart });
        });

        builder.Entity<ChatAiUsageReservation>(b =>
        {
            b.ToTable(SufiComChatDbProperties.DbTablePrefix + "AiUsageReservations", SufiComChatDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();

            b.Property(x => x.SessionId).IsRequired();
            b.Property(x => x.ConversationKind).IsRequired();
            b.Property(x => x.AccessMode).IsRequired();
            b.Property(x => x.OperationKind).IsRequired();
            b.Property(x => x.SourceEntityType).HasMaxLength(ChatConsts.MaxLinkedEntityTypeLength);
            b.Property(x => x.SourceEntityId).HasMaxLength(ChatConsts.MaxLinkedEntityIdLength);
            b.Property(x => x.LinkedEntityType).HasMaxLength(ChatConsts.MaxLinkedEntityTypeLength);
            b.Property(x => x.LinkedEntityId).HasMaxLength(ChatConsts.MaxLinkedEntityIdLength);
            b.Property(x => x.ProviderName).HasMaxLength(ChatConsts.MaxProviderNameLength);
            b.Property(x => x.WorkspaceName).HasMaxLength(ChatConsts.MaxWorkspaceNameLength);
            b.Property(x => x.WalletProviderName).HasMaxLength(ChatConsts.MaxProviderNameLength);
            b.Property(x => x.BillingSubjectType).HasMaxLength(ChatConsts.MaxLinkedEntityTypeLength);
            b.Property(x => x.BillingSubjectId).HasMaxLength(ChatConsts.MaxLinkedEntityIdLength);
            b.Property(x => x.Currency).HasMaxLength(ChatConsts.MaxCurrencyLength);
            b.Property(x => x.DenyReason).HasMaxLength(ChatConsts.MaxUsageReasonLength);
            b.Property(x => x.ReservedAt).IsRequired();
            b.Property(x => x.Status).IsRequired();

            b.HasIndex(x => new { x.TenantId, x.ReservedAt });
            b.HasIndex(x => new { x.TenantId, x.SessionId, x.OperationKind, x.ReservedAt });
            b.HasIndex(x => new { x.SessionId, x.OperationKind, x.Status });
            b.HasIndex(x => new { x.OperatorUserId, x.OperationKind, x.ReservedAt });
            b.HasIndex(x => new { x.TenantId, x.OperationKind, x.RecordedAt });
        });
    }

    /// <summary>
    /// Rows without an assistant turn are left out of the unique index.
    /// SQL Server and SQLite quote identifiers differently.
    /// </summary>
    private static string AssistantOperationIndexFilter(string? databaseProvider)
    {
        return databaseProvider?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true
            ? "\"AssistantOperationId\" IS NOT NULL AND \"IsDeleted\" = 0"
            : "[AssistantOperationId] IS NOT NULL AND [IsDeleted] = 0";
    }

    /// <summary>
    /// Host rows have a null tenant. SQL Server and SQLite quote the filtered unique index differently.
    /// </summary>
    internal static string HostUsageCounterFilter(string? databaseProvider)
    {
        return databaseProvider?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true
            ? "\"TenantId\" IS NULL"
            : "[TenantId] IS NULL";
    }
}
