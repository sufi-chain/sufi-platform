using System.Collections;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.Auditing;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareDefinition : FullAuditedAggregateRoot<Guid>, IMultiTenant, IHasEntityVersion
{
    public const string RequiredContextKeysPropertyName = "RequiredContextKeys";

    /// <summary>
    /// sufi-chain#384 slice 5: property name used to migrate agent tool scope from ExtraProperties.
    /// Values: null/empty = user's own permissions (inherit), "ReadOnly", "Full".
    /// </summary>
    public const string AgentToolScopePropertyName = HooshvareAgentToolScopeValues.PropertyName;

    /// <summary>
    /// sufi-chain#384 slice 5: special value to clear the agent tool scope (inherit from user).
    /// </summary>
    public const string AgentToolScopeInherit = HooshvareAgentToolScopeValues.Inherit;

    public virtual Guid? TenantId { get; protected set; }

    public virtual string? Key { get; protected set; }

    public virtual string SourceModule { get; protected set; } = string.Empty;

    public virtual string? RequiredFeatureName { get; protected set; }

    public virtual bool IsStatic { get; protected set; }

    public virtual string DisplayName { get; protected set; } = string.Empty;

    public virtual string? Description { get; protected set; }

    public virtual HooshvareKind Kind { get; protected set; }

    public virtual string? LocalizationResourceName { get; protected set; }

    public virtual string Purpose { get; protected set; } = string.Empty;

    public virtual Guid WorkspaceId { get; protected set; }

    public virtual bool IsEnabled { get; protected set; }

    public virtual bool DefaultEnabled { get; protected set; }

    public virtual bool IsPublic { get; protected set; }

    public virtual bool PersistChatSession { get; protected set; }

    public virtual string SystemPrompt { get; protected set; } = string.Empty;

    public virtual int PromptVersion { get; protected set; }

    public virtual string? ShortcutPromptsJson { get; protected set; }

    public virtual bool AllowUserModelSelection { get; protected set; }

    public virtual List<Guid> AllowedModelConfigurationIds { get; protected set; } = new();

    public virtual HooshvareRuntimeOptions RuntimeOptions { get; protected set; } = new();

    public virtual List<string> RequiredContextKeys { get; protected set; } = new();

    public virtual string? AgentToolScope { get; protected set; }

    public virtual int EntityVersion { get; protected set; }

    protected HooshvareDefinition()
    {
    }

    public HooshvareDefinition(
        Guid id,
        Guid? tenantId,
        string sourceModule,
        string displayName,
        HooshvareKind kind,
        string purpose,
        Guid workspaceId,
        string systemPrompt,
        bool persistChatSession,
        bool isPublic = false,
        string? key = null,
        bool isStatic = false,
        bool defaultEnabled = true)
        : base(id)
    {
        TenantId = tenantId;
        Kind = kind;
        DefaultEnabled = defaultEnabled;
        IsEnabled = defaultEnabled;
        IsPublic = isPublic;
        IsStatic = isStatic;
        PromptVersion = 0;
        EntityVersion = -1;
        if (!key.IsNullOrWhiteSpace())
        {
            SetKey(key);
        }

        SetSourceModule(sourceModule);
        Rename(displayName);
        SetPurpose(purpose);
        // Guid.Empty means the definition exists before any workspace is available.
        // Runtime stays blocked until SetWorkspaceId assigns a real workspace.
        if (workspaceId == Guid.Empty)
        {
            WorkspaceId = Guid.Empty;
        }
        else
        {
            SetWorkspaceId(workspaceId);
        }
        SetPrompt(systemPrompt, incrementVersion: false);
        SetPersistence(persistChatSession);
        SetModelSelectionPolicy(allowUserModelSelection: false, allowedModelConfigurationIds: null);
    }

    public virtual void SetKey(string key)
    {
        Key = Check.Length(
            Check.NotNullOrWhiteSpace(key, nameof(key)),
            nameof(key),
            HooshvareConsts.MaxKeyLength);
    }

    public virtual bool EnsureCustomKey()
    {
        if (!Key.IsNullOrWhiteSpace())
        {
            return false;
        }

        SetKey($"custom.{Id:N}");
        return true;
    }

    public virtual void MarkAsStatic()
    {
        IsStatic = true;
    }

    public virtual void SetSourceModule(string sourceModule)
    {
        SourceModule = Check.Length(
            Check.NotNullOrWhiteSpace(sourceModule, nameof(sourceModule)),
            nameof(sourceModule),
            HooshvareConsts.MaxSourceModuleLength)!;
    }

    public virtual void SetRequiredFeatureName(string? requiredFeatureName)
    {
        RequiredFeatureName = requiredFeatureName.IsNullOrWhiteSpace()
            ? null
            : Check.Length(
                requiredFeatureName,
                nameof(requiredFeatureName),
                HooshvareConsts.MaxSourceModuleLength);
    }

    public virtual void Rename(string displayName)
    {
        DisplayName = Check.Length(
            Check.NotNullOrWhiteSpace(displayName, nameof(displayName)),
            nameof(displayName),
            HooshvareConsts.MaxDisplayNameLength)!;
    }

    public virtual void SetDescription(string? description)
    {
        Description = description.IsNullOrWhiteSpace()
            ? null
            : Check.Length(description, nameof(description), HooshvareConsts.MaxDescriptionLength);
    }

    public virtual void SetPurpose(string purpose)
    {
        Purpose = Check.Length(
            Check.NotNullOrWhiteSpace(purpose, nameof(purpose)),
            nameof(purpose),
            HooshvareConsts.MaxPurposeLength)!;
    }

    public virtual void SetLocalizationResourceName(string? localizationResourceName)
    {
        LocalizationResourceName = localizationResourceName.IsNullOrWhiteSpace()
            ? null
            : Check.Length(
                localizationResourceName,
                nameof(localizationResourceName),
                HooshvareConsts.MaxLocalizationResourceNameLength);
    }

    public virtual void SetWorkspaceId(Guid workspaceId)
    {
        if (workspaceId == Guid.Empty)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidWorkspace);
        }

        WorkspaceId = workspaceId;
    }

    public virtual void SetPrompt(string systemPrompt, bool incrementVersion = true)
    {
        SystemPrompt = Check.Length(
            Check.NotNullOrWhiteSpace(systemPrompt, nameof(systemPrompt)),
            nameof(systemPrompt),
            HooshvareConsts.MaxSystemPromptLength)!;

        if (incrementVersion)
        {
            PromptVersion++;
        }
    }

    public virtual void SetShortcutPrompts(string? shortcutPromptsJson)
    {
        ShortcutPromptsJson = shortcutPromptsJson.IsNullOrWhiteSpace()
            ? null
            : Check.Length(shortcutPromptsJson, nameof(shortcutPromptsJson), HooshvareConsts.MaxShortcutPromptsJsonLength);
    }

    public virtual void SetRuntimeOptions(HooshvareRuntimeOptions? runtimeOptions)
    {
        if (runtimeOptions?.WebSearchMaxResults is < 1 or > 10 || runtimeOptions?.WebSearchMaxPagesToFetch is < 0 or > 5)
            throw new Volo.Abp.BusinessException("AIHooshvare:InvalidPlaygroundConfiguration");
        RuntimeOptions = runtimeOptions ?? new HooshvareRuntimeOptions();
    }

    public virtual void SetModelSelectionPolicy(
        bool allowUserModelSelection,
        IEnumerable<Guid>? allowedModelConfigurationIds)
    {
        AllowUserModelSelection = allowUserModelSelection;
        AllowedModelConfigurationIds = NormalizeAllowedModelConfigurationIds(allowedModelConfigurationIds);
    }

    public virtual IReadOnlyList<string> GetRequiredContextKeys()
    {
        if (RequiredContextKeys.Count > 0)
        {
            return NormalizeRequiredContextKeys(RequiredContextKeys);
        }

        // ExtraProperties generic GetProperty<T> only supports primitives.
        return NormalizeRequiredContextKeys(this.GetProperty(RequiredContextKeysPropertyName));
    }

    public virtual void SetRequiredContextKeys(IEnumerable<string>? requiredContextKeys)
    {
        RequiredContextKeys = NormalizeRequiredContextKeys(requiredContextKeys).ToList();
        ExtraProperties.Remove(RequiredContextKeysPropertyName);
    }

    /// <summary>
    /// Gets the stored agent tool scope.
    /// Returns null when not set (means user's own permissions), otherwise the canonical
    /// <see cref="HooshvareAgentToolScopeValues.ReadOnly"/>/<see cref="HooshvareAgentToolScopeValues.Full"/> value.
    /// </summary>
    public virtual string? GetAgentToolScope()
    {
        var value = AgentToolScope;
        if (value.IsNullOrWhiteSpace())
        {
            value = this.GetProperty(AgentToolScopePropertyName) as string;
        }

        return HooshvareAgentToolScopeValues.Resolve(value);
    }

    /// <summary>
    /// Sets the agent tool scope on the hooshvare.
    /// Use <see cref="AgentToolScopeInherit"/> to clear the scope (user's own permissions).
    /// Valid values: "ReadOnly", "Full", or "Inherit" to clear.
    /// </summary>
    public virtual void SetAgentToolScope(string? value)
    {
        var normalized = HooshvareAgentToolScopeValues.Normalize(value, out var isValid);
        if (!isValid)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope)
                .WithData("Value", value ?? string.Empty);
        }

        AgentToolScope = Check.Length(normalized, nameof(value), HooshvareConsts.MaxAgentToolScopeLength);
        ExtraProperties.Remove(AgentToolScopePropertyName);
    }

    private static IReadOnlyList<string> NormalizeRequiredContextKeys(object? value)
    {
        if (value == null)
        {
            return Array.Empty<string>();
        }

        IEnumerable<string?>? keys = value switch
        {
            IEnumerable<string> strings => strings,
            JsonElement { ValueKind: JsonValueKind.Array } element =>
                element.EnumerateArray()
                    .Where(item => item.ValueKind == JsonValueKind.String)
                    .Select(item => item.GetString()),
            string json => json.IsNullOrWhiteSpace()
                ? Array.Empty<string?>()
                : JsonSerializer.Deserialize<List<string>>(json),
            IEnumerable enumerable and not string =>
                enumerable.Cast<object?>().Select(item => item?.ToString()),
            _ => null
        };

        return NormalizeRequiredContextKeys(keys);
    }

    private static List<Guid> NormalizeAllowedModelConfigurationIds(IEnumerable<Guid>? allowedModelConfigurationIds)
    {
        return (allowedModelConfigurationIds ?? Array.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
    }

    private static IReadOnlyList<string> NormalizeRequiredContextKeys(IEnumerable<string?>? requiredContextKeys)
    {
        return (requiredContextKeys ?? Array.Empty<string?>())
            .Where(key => !key.IsNullOrWhiteSpace())
            .Select(key => key!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public virtual void SetPersistence(bool persistChatSession)
    {
        PersistChatSession = persistChatSession;
    }

    public virtual void SetVisibility(bool isPublic)
    {
        IsPublic = isPublic;
    }

    public virtual void Enable()
    {
        IsEnabled = true;
    }

    public virtual void Disable()
    {
        IsEnabled = false;
    }

    public virtual bool TryApplySeed(PlatformHooshvareSeedDefinition seed)
    {
        Check.NotNull(seed, nameof(seed));
        AdoptLegacySeedOwnership(seed);
        ValidateSeedIdentity(seed);

        if (EntityVersion >= seed.EntityVersion)
        {
            return false;
        }

        var previousDefaultEnabled = DefaultEnabled;

        Rename(seed.DisplayName);
        SetKind(seed.Kind);
        SetLocalizationResourceName(seed.LocalizationResourceName);
        SetRequiredFeatureName(seed.RequiredFeatureName);
        SetPersistence(seed.PersistChatSession);
        SetVisibility(seed.IsPublic);
        SetPrompt(seed.SystemPrompt, incrementVersion: false);
        SetRuntimeOptions(seed.RuntimeOptions);
        SetRequiredContextKeys(seed.RequiredContextKeys);
        SetShortcutPrompts(seed.ShortcutPromptsJson);
        SetModelSelectionPolicy(seed.AllowUserModelSelection, seed.AllowedModelConfigurationIds);
        DefaultEnabled = seed.DefaultEnabled;
        // Platform policy flip default-off → default-on enables existing rows; admin Disable() still wins on later upgrades.
        if (!previousDefaultEnabled && seed.DefaultEnabled)
        {
            Enable();
        }
        SetEntityVersion(seed.EntityVersion);
        MarkAsStatic();

        return true;
    }

    protected virtual void AdoptLegacySeedOwnership(PlatformHooshvareSeedDefinition seed)
    {
        if (SourceModule.IsNullOrWhiteSpace())
        {
            SetSourceModule(seed.SourceModule);
        }
    }

    public virtual void SetKind(HooshvareKind kind)
    {
        Kind = kind;
    }

    public virtual void ValidateSeedIdentity(PlatformHooshvareSeedDefinition seed)
    {
        Check.NotNull(seed, nameof(seed));

        if (!string.Equals(Key, seed.Key, StringComparison.Ordinal)
            || !string.Equals(SourceModule, seed.SourceModule, StringComparison.Ordinal)
            || !string.Equals(Purpose, seed.Purpose, StringComparison.Ordinal))
        {
            throw new BusinessException(AIHooshvareErrorCodes.SeedIdentityMismatch)
                .WithData("Key", Key ?? string.Empty)
                .WithData("SeedKey", seed.Key ?? string.Empty)
                .WithData("SourceModule", SourceModule ?? string.Empty)
                .WithData("SeedSourceModule", seed.SourceModule ?? string.Empty)
                .WithData("Purpose", Purpose ?? string.Empty)
                .WithData("SeedPurpose", seed.Purpose ?? string.Empty)
                .WithData("Kind", Kind)
                .WithData("SeedKind", seed.Kind);
        }
    }

    public virtual void SetEntityVersion(int entityVersion)
    {
        if (entityVersion < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(entityVersion));
        }

        EntityVersion = entityVersion;
    }
}
