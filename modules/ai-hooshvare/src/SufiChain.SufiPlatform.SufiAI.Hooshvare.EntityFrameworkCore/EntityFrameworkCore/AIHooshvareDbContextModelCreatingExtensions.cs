using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.ChangeTracking;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

using Volo.Abp;

using Volo.Abp.EntityFrameworkCore.Modeling;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;



public static class AIHooshvareDbContextModelCreatingExtensions

{

    public static void ConfigureSufiAIHooshvare(this ModelBuilder builder)

    {

        Check.NotNull(builder, nameof(builder));



        builder.Entity<HooshvareDefinition>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareDefinitions", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(HooshvareConsts.MaxDisplayNameLength);

            b.Property(x => x.Key).HasMaxLength(HooshvareConsts.MaxKeyLength);

            b.Property(x => x.SourceModule).IsRequired().HasMaxLength(HooshvareConsts.MaxSourceModuleLength);

            b.Property(x => x.RequiredFeatureName).HasMaxLength(HooshvareConsts.MaxSourceModuleLength);

            b.Property(x => x.IsStatic).IsRequired();

            b.Property(x => x.Description).HasMaxLength(HooshvareConsts.MaxDescriptionLength);

            b.Property(x => x.Kind).IsRequired();

            b.Property(x => x.LocalizationResourceName).HasMaxLength(HooshvareConsts.MaxLocalizationResourceNameLength);

            b.Property(x => x.Purpose).IsRequired().HasMaxLength(HooshvareConsts.MaxPurposeLength);

            b.Property(x => x.WorkspaceId).IsRequired();

            b.HasIndex(x => x.WorkspaceId);

            b.Property(x => x.IsEnabled).IsRequired();

            b.Property(x => x.DefaultEnabled).IsRequired();

            b.Property(x => x.IsPublic).IsRequired();

            b.Property(x => x.PersistChatSession).IsRequired();

            b.Property(x => x.SystemPrompt).IsRequired().HasMaxLength(HooshvareConsts.MaxSystemPromptLength);

            b.Property(x => x.PromptVersion).IsRequired();

            b.Property(x => x.EntityVersion).IsRequired();

            b.Property(x => x.ShortcutPromptsJson).HasMaxLength(HooshvareConsts.MaxShortcutPromptsJsonLength);

            b.Property(x => x.RequiredContextKeys)
                .HasConversion(
                    value => JsonSerializer.Serialize(value ?? new List<string>(), JsonSerializerOptions.Default),
                    value => DeserializeStringList(value))
                .HasMaxLength(HooshvareConsts.MaxRequiredContextKeysJsonLength)
                .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                    (left, right) => left!.SequenceEqual(right!),
                    value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item == null ? 0 : StringComparer.Ordinal.GetHashCode(item))),
                    value => value.ToList()));

            b.Property(x => x.AgentToolScope).HasMaxLength(HooshvareConsts.MaxAgentToolScopeLength);

            b.Property(x => x.AllowUserModelSelection).IsRequired();

            b.Property(x => x.AllowedModelConfigurationIds)

                .HasConversion(

                    value => JsonSerializer.Serialize(value ?? new List<Guid>(), JsonSerializerOptions.Default),

                    value => DeserializeGuidList(value))

                .HasMaxLength(HooshvareConsts.MaxAllowedModelConfigurationIdsJsonLength)

                .Metadata.SetValueComparer(new ValueComparer<List<Guid>>(

                    (left, right) => left!.SequenceEqual(right!),

                    value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),

                    value => value.ToList()));

            b.OwnsOne(x => x.RuntimeOptions, runtimeOptions =>

            {

                // Dedicated typed fields stay on HooshvareRuntimeOptions; Dictionary/List must be

                // value-converted so EF does not treat them as navigations (not ExtraProperties).

                runtimeOptions.Property(x => x.UseWebSearch);
                runtimeOptions.Property(x => x.WebSearchMaxResults);
                runtimeOptions.Property(x => x.WebSearchMaxPagesToFetch);
                runtimeOptions.Property(x => x.RagMetadataFilters)

                    .HasConversion(

                        value => JsonSerializer.Serialize(

                            value ?? new Dictionary<string, string>(),

                            JsonSerializerOptions.Default),

                        value => DeserializeStringDictionary(value))

                    .HasMaxLength(HooshvareConsts.MaxRagMetadataFiltersJsonLength)

                    .Metadata.SetValueComparer(new ValueComparer<Dictionary<string, string>>(

                        (left, right) => ReferenceEquals(left, right) ||

                            (left != null && right != null &&

                             left.OrderBy(item => item.Key, StringComparer.Ordinal)

                                 .SequenceEqual(right.OrderBy(item => item.Key, StringComparer.Ordinal))),

                        value => value.Aggregate(

                            0,

                            (hash, item) => HashCode.Combine(

                                hash,

                                item.Key.GetHashCode(StringComparison.Ordinal),

                                item.Value.GetHashCode(StringComparison.Ordinal))),

                        value => new Dictionary<string, string>(value, StringComparer.Ordinal)));



                runtimeOptions.Property(x => x.AllowedMcpToolNames)

                    .HasConversion(

                        value => string.Join(",", value),

                        value => value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList())

                    .Metadata.SetValueComparer(new ValueComparer<List<string>>(

                        (left, right) => left!.SequenceEqual(right!),

                        value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),

                        value => value.ToList()));

            });



            b.HasIndex(x => x.Purpose);

            b.HasIndex(x => x.TenantId);

            b.HasIndex(x => new { x.TenantId, x.SourceModule });

            b.HasIndex(x => new { x.TenantId, x.Key })

                .IsUnique()

                .HasFilter("[IsDeleted] = 0 AND [Key] IS NOT NULL AND [Key] <> ''");

        });



        builder.Entity<HooshvareContextSession>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextSessions", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.WorkspaceId).IsRequired();

            b.Property(x => x.WorkspaceName).IsRequired().HasMaxLength(HooshvareConsts.MaxWorkspaceNameLength);

            b.Property(x => x.Model).HasMaxLength(256);

            b.Property(x => x.MaxContextTokens).IsRequired();

            b.Property(x => x.CurrentSummary).HasMaxLength(HooshvareConsts.MaxContextSummaryLength);

            b.Property(x => x.SummaryVersion).IsRequired();



            b.HasIndex(x => x.HooshvareId);

            b.HasIndex(x => x.WorkspaceId);

            b.HasIndex(x => x.TenantId);

        });



        builder.Entity<HooshvareContextTurn>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextTurns", AIHooshvareDbProperties.DbSchema);
            b.Property(x => x.WebResearchFailureCode).HasMaxLength(64);

            b.ConfigureByConvention();

            b.ConfigureMultiTenant();



            b.Property(x => x.SessionId).IsRequired();

            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.WorkspaceId).IsRequired();

            b.Property(x => x.WorkspaceName).IsRequired().HasMaxLength(HooshvareConsts.MaxWorkspaceNameLength);

            b.Property(x => x.Model).HasMaxLength(256);

            b.Property(x => x.EstimatedInputTokens).IsRequired();

            b.Property(x => x.UsedRag).IsRequired();

            b.Property(x => x.UsedMcp).IsRequired();

            b.Property(x => x.DurationMs).IsRequired();

            b.Property(x => x.Status).IsRequired().HasMaxLength(64);

            b.Property(x => x.ErrorMessage).HasMaxLength(2048);



            b.HasIndex(x => x.SessionId);

            b.HasIndex(x => x.HooshvareId);

            b.HasIndex(x => x.TenantId);

        });



        builder.Entity<HooshvareContextSegment>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareContextSegments", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureMultiTenant();



            b.Property(x => x.SessionId).IsRequired();

            b.Property(x => x.SegmentKey).IsRequired().HasMaxLength(128);

            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(256);

            b.Property(x => x.EstimatedTokens).IsRequired();

            b.Property(x => x.SortOrder).IsRequired();



            b.HasIndex(x => x.SessionId);

            b.HasIndex(x => x.TurnId);

            b.HasIndex(x => x.TenantId);

        });



        builder.Entity<HooshvarePlaygroundSessionState>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvarePlaygroundSessionStates", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.ChatSessionId).IsRequired();

            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.OwnerUserId).IsRequired();

            b.Property(x => x.DraftConfigurationJson)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationJsonLength);

            b.Property(x => x.BaseConfigurationFingerprint)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationFingerprintLength);

            b.Property(x => x.LastPreviewJson)

                .HasMaxLength(HooshvareConsts.MaxPreviewJsonLength);



            b.HasIndex(x => new { x.TenantId, x.ChatSessionId }).IsUnique().HasFilter("[IsDeleted] = 0");

            b.HasIndex(x => new { x.TenantId, x.HooshvareId, x.OwnerUserId });

        });



        builder.Entity<HooshvareImprovementProposal>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareImprovementProposals", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.ChatSessionId).IsRequired();

            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.OwnerUserId).IsRequired();

            b.Property(x => x.BaseConfigurationFingerprint)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationFingerprintLength);

            b.Property(x => x.ProposedConfigurationJson)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationJsonLength);

            b.Property(x => x.Rationale)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxProposalRationaleLength);

            b.Property(x => x.Status).IsRequired();



            b.HasIndex(x => new { x.TenantId, x.ChatSessionId, x.HooshvareId, x.OwnerUserId });

            b.HasIndex(x => new { x.TenantId, x.HooshvareId, x.Status });

        });



        builder.Entity<HooshvareDefinitionOverride>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareDefinitionOverrides", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.ConfigurationJson)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationJsonLength);

            b.Property(x => x.BaseSeedEntityVersion).IsRequired();

            b.Property(x => x.BaseSeedConfigurationFingerprint)

                .IsRequired()

                .HasMaxLength(HooshvareConsts.MaxConfigurationFingerprintLength);



            b.HasIndex(x => new { x.TenantId, x.HooshvareId }).IsUnique().HasFilter("[IsDeleted] = 0");

        });



        builder.Entity<HooshvareRagProjectBinding>(b =>

        {

            b.ToTable(AIHooshvareDbProperties.DbTablePrefix + "HooshvareRagProjectBindings", AIHooshvareDbProperties.DbSchema);

            b.ConfigureByConvention();

            b.ConfigureFullAuditedAggregateRoot();

            b.ConfigureMultiTenant();



            b.Property(x => x.HooshvareId).IsRequired();

            b.Property(x => x.ProjectId).IsRequired();

            b.Property(x => x.SourceName)

                .IsRequired()

                .HasMaxLength(128);

            b.Property(x => x.IsEnabled).IsRequired();



            b.HasIndex(x => new { x.TenantId, x.HooshvareId, x.ProjectId, x.SourceName })

                .IsUnique()

                .HasFilter("[IsDeleted] = 0");

            b.HasIndex(x => new { x.TenantId, x.HooshvareId, x.IsEnabled });

            b.HasIndex(x => new { x.TenantId, x.ProjectId, x.IsEnabled });

        });

        builder.ConfigureAgentFoundations();

    }

    private static List<Guid> DeserializeGuidList(string? value)

    {

        if (string.IsNullOrWhiteSpace(value))

        {

            return new List<Guid>();

        }



        return JsonSerializer.Deserialize<List<Guid>>(value, JsonSerializerOptions.Default) ?? new List<Guid>();

    }



    private static Dictionary<string, string> DeserializeStringDictionary(string? value)

    {

        if (string.IsNullOrWhiteSpace(value))

        {

            return new Dictionary<string, string>();

        }



        return JsonSerializer.Deserialize<Dictionary<string, string>>(value, JsonSerializerOptions.Default)

            ?? new Dictionary<string, string>();

    }

    private static List<string> DeserializeStringList(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new List<string>();
        }

        return JsonSerializer.Deserialize<List<string>>(value, JsonSerializerOptions.Default) ?? new List<string>();
    }

}

