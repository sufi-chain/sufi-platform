using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Connections;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Communication.Entities;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;

public static class SufiComDbContextModelCreatingExtensions
{
    public static void ConfigureSufiCom(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ChannelMessageAudit>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "ChannelMessageAudits", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Source).HasMaxLength(ChannelMessageAuditConsts.MaxSourceLength);
            b.Property(x => x.Category).HasMaxLength(ChannelMessageAuditConsts.MaxCategoryLength);
            b.Property(x => x.RecipientAddress).HasMaxLength(ChannelMessageAuditConsts.MaxRecipientAddressLength);
            b.Property(x => x.RecipientDisplayName).HasMaxLength(ChannelMessageAuditConsts.MaxRecipientDisplayNameLength);
            b.Property(x => x.TemplateKey).HasMaxLength(ChannelMessageAuditConsts.MaxTemplateKeyLength);
            b.Property(x => x.Culture).HasMaxLength(ChannelMessageAuditConsts.MaxCultureLength);
            b.Property(x => x.RenderedSubject).HasMaxLength(ChannelMessageAuditConsts.MaxRenderedSubjectLength);
            b.Property(x => x.RenderedContent).HasMaxLength(ChannelMessageAuditConsts.MaxRenderedContentLength);
            b.Property(x => x.ProviderCode).HasMaxLength(ChannelMessageAuditConsts.MaxProviderCodeLength);
            b.Property(x => x.ExternalId).HasMaxLength(ChannelMessageAuditConsts.MaxExternalIdLength);
            b.Property(x => x.Channel).IsRequired().HasConversion<int>();
            b.Property(x => x.State).IsRequired().HasConversion<int>();
            b.Property(x => x.Priority).IsRequired().HasConversion<int>();
            b.Property(x => x.FailureReason).HasMaxLength(ChannelMessageAuditConsts.MaxFailureReasonLength);
            b.Property(x => x.FailureCode).HasMaxLength(ChannelMessageAuditConsts.MaxFailureCodeLength);
            b.Property(x => x.ExceptionType).HasMaxLength(ChannelMessageAuditConsts.MaxExceptionTypeLength);

            b.HasIndex(x => new { x.TenantId, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.Channel, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.State, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.NotificationId });
            b.HasIndex(x => new { x.TenantId, x.RecipientAddress, x.CreationTime });
            b.HasIndex(x => new { x.TenantId, x.Source, x.Category, x.CreationTime });
        });

        builder.Entity<ChannelMessageStatsDaily>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "ChannelMessageStatsDaily", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.StatDate).IsRequired();
            b.Property(x => x.Channel).IsRequired().HasConversion<int>();
            b.Property(x => x.LastUpdatedAt).IsRequired();

            b.HasIndex(x => new { x.TenantId, x.StatDate, x.Channel }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.StatDate });
        });

        builder.Entity<MessageTemplate>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "MessageTemplates", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.TemplateKey).IsRequired().HasMaxLength(SufiComConsts.MaxTemplateKeyLength);
            b.Property(x => x.Culture).IsRequired().HasMaxLength(16);
            b.Property(x => x.Content).IsRequired();
            b.Property(x => x.Channel).IsRequired().HasConversion<int>();
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.VariablesJson).HasMaxLength(4000);

            b.HasIndex(x => new { x.TemplateKey, x.Culture, x.TenantId }).IsUnique().HasFilter("[IsDeleted] = 0");
            b.HasIndex(x => x.TemplateKey);
            b.HasIndex(x => x.Channel);
        });

        builder.Entity<InboxNotification>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "InboxNotifications", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(InboxNotificationConsts.MaxTitleLength);
            b.Property(x => x.Body).HasMaxLength(InboxNotificationConsts.MaxBodyLength);
            b.Property(x => x.Severity).IsRequired().HasConversion<int>();
            b.Property(x => x.Category).HasMaxLength(InboxNotificationConsts.MaxCategoryLength);
            b.Property(x => x.Source).HasMaxLength(InboxNotificationConsts.MaxSourceLength);
            b.Property(x => x.Url).HasMaxLength(InboxNotificationConsts.MaxUrlLength);

            b.HasIndex(x => new { x.TenantId, x.UserId, x.IsRead });
            b.HasIndex(x => new { x.TenantId, x.NotificationId, x.UserId }).IsUnique();
            b.HasIndex(x => x.CreationTime);
            b.HasIndex(x => x.Category);
        });

        builder.Entity<TelegramBotConnection>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "TelegramBotConnections", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();
            b.ConfigureFullAuditedAggregateRoot();
            b.ConfigureMultiTenant();
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(TelegramBotConnectionConsts.MaxDisplayNameLength);
            b.Property(x => x.EncryptedSecrets).IsRequired();
            b.Property(x => x.BotUsername).HasMaxLength(TelegramBotConnectionConsts.MaxBotUsernameLength);
            b.Property(x => x.IsEnabled).IsRequired();
            b.HasIndex(x => x.TenantId);
        });

        builder.Entity<TelegramConnection>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "TelegramConnections", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(TelegramConnectionConsts.MaxPhoneNumberLength);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(TelegramConnectionConsts.MaxDisplayNameLength);
            b.Property(x => x.RoleLabel).HasMaxLength(TelegramConnectionConsts.MaxRoleLabelLength);
            b.Property(x => x.AuthState).IsRequired().HasConversion<int>();
            b.Property(x => x.ForeignSessionKey).HasMaxLength(TelegramConnectionConsts.MaxForeignSessionKeyLength);
            b.Property(x => x.LastErrorCode).HasMaxLength(TelegramConnectionConsts.MaxLastErrorCodeLength);

            b.HasIndex(x => new { x.TenantId });
            b.HasIndex(x => new { x.TenantId, x.IsDefaultOutbound });
            b.HasIndex(x => x.ForeignSessionKey);
        });

        builder.Entity<TelegramConnectionRateLimit>(b =>
        {
            b.ToTable(SufiComDbProperties.DbTablePrefix + "TelegramConnectionRateLimits", SufiComDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.ConnectionId).IsRequired();
            b.Property(x => x.Date).IsRequired();
            // One row per connection per UTC date.
            b.HasIndex(x => new { x.ConnectionId, x.Date }).IsUnique();
            b.HasIndex(x => new { x.TenantId, x.Date });
        });

        builder.ConfigureBusinessChannels();
    }
}
