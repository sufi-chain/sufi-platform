using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.EntityFrameworkCore;

public static class LiveChatDbContextModelCreatingExtensions
{
    public static void ConfigureLiveChat(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<LiveChatSessionProfile>(b =>
        {
            b.ToTable(HelpDeskLiveChatDbProperties.DbTablePrefix + "SessionProfiles", HelpDeskLiveChatDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ChatSessionId).IsRequired();
            b.Property(x => x.InboxId).IsRequired();
            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.HandoffMode).IsRequired();
           b.Property(x => x.VisitorDisplayName).HasMaxLength(LiveChatConsts.MaxVisitorDisplayNameLength);
           b.Property(x => x.VisitorRatingComment).HasMaxLength(LiveChatConsts.MaxVisitorRatingCommentLength);
           b.Property(x => x.AiWorkspaceId);

           b.HasIndex(x => x.TenantId);
           b.HasIndex(x => x.ChatSessionId).IsUnique().HasFilter("[IsDeleted] = 0");
           b.HasIndex(x => x.InboxId);
           b.HasIndex(x => x.ProjectId);
           b.HasIndex(x => x.TicketIntakeDraftId);
           b.HasIndex(x => x.AssignedOperatorId);
           b.HasIndex(x => x.HandoffMode);
           b.HasIndex(x => new { x.InboxId, x.HandoffMode, x.QueuedAt });
            // Idle-sweep worker: cheap lookup of open sessions past their activity cutoff.
            b.HasIndex(x => new { x.ClosedAt, x.HandoffMode, x.LastActivityAt });

            b.HasMany(x => x.HandoffAudits)
                .WithOne()
                .HasForeignKey(x => x.SessionProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LiveChatHandoffAudit>(b =>
        {
            b.ToTable(HelpDeskLiveChatDbProperties.DbTablePrefix + "HandoffAudits", HelpDeskLiveChatDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.SessionProfileId).IsRequired();
            b.Property(x => x.Reason).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.SessionProfileId);
            b.HasIndex(x => x.OccurredAt);
        });

        builder.Entity<LiveChatInboxConfig>(b =>
        {
            b.ToTable(HelpDeskLiveChatDbProperties.DbTablePrefix + "InboxConfigs", HelpDeskLiveChatDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ProjectId).IsRequired();
            b.Property(x => x.Name).IsRequired().HasMaxLength(LiveChatConsts.MaxInboxNameLength);
            b.Property(x => x.Slug).IsRequired().HasMaxLength(LiveChatConsts.MaxInboxSlugLength);
            b.Property(x => x.EmbedToken).IsRequired().HasMaxLength(LiveChatConsts.MaxEmbedTokenLength);
            b.Property(x => x.DefaultAiHooshvareId);
            // AllowedOrigins is a primitive List<string> -> JSON column (EF Core 10 native).
            b.Property(x => x.AllowedOrigins).IsRequired();
            b.Property(x => x.LanguageStepEnabled).IsRequired().HasDefaultValue(false);
            b.Property(x => x.OfferedLanguages).IsRequired();
            b.HasIndex(x => x.IntakeFormDefinitionId);

            b.Property(x => x.WidgetOptions)
                .HasConversion(
                    value => JsonSerializer.Serialize(value ?? LiveChatWidgetOptions.CreateDefault(), JsonSerializerOptions.Default),
                    value => string.IsNullOrWhiteSpace(value)
                        ? LiveChatWidgetOptions.CreateDefault()
                        : JsonSerializer.Deserialize<LiveChatWidgetOptions>(value, JsonSerializerOptions.Default)
                          ?? LiveChatWidgetOptions.CreateDefault())
                .HasColumnType("nvarchar(max)")
                .IsRequired()
                .Metadata.SetValueComparer(new ValueComparer<LiveChatWidgetOptions>(
                    (left, right) => JsonSerializer.Serialize(left ?? LiveChatWidgetOptions.CreateDefault(), JsonSerializerOptions.Default)
                        == JsonSerializer.Serialize(right ?? LiveChatWidgetOptions.CreateDefault(), JsonSerializerOptions.Default),
                    value => JsonSerializer.Serialize(value ?? LiveChatWidgetOptions.CreateDefault(), JsonSerializerOptions.Default)
                        .GetHashCode(StringComparison.Ordinal),
                    value => (value ?? LiveChatWidgetOptions.CreateDefault()).Clone()));

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.Slug);
            b.HasIndex(x => new { x.TenantId, x.EmbedToken }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => new { x.ProjectId, x.Slug }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<OperatorPresence>(b =>
        {
            b.ToTable(HelpDeskLiveChatDbProperties.DbTablePrefix + "OperatorPresence", HelpDeskLiveChatDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.OperatorUserId).IsRequired();
            b.Property(x => x.Status).IsRequired();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => new { x.TenantId, x.OperatorUserId }).IsUnique();
        });
    }
}
