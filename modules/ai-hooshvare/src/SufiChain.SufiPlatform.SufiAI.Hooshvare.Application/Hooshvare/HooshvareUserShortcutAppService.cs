using System;

using System.Collections.Generic;

using System.Globalization;

using System.Linq;

using System.Threading;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using Microsoft.Extensions.Localization;

using SufiChain.SufiPlatform.Application.Services;

using SufiChain.SufiPlatform.Features;

using SufiChain.SufiPlatform.Settings;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;

using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;

using Volo.Abp;

using Volo.Abp.Settings;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



[RequiresFeature(SufiAiHooshvaresFeatures.Enable)]

[Authorize(AIHooshvarePermissions.Use)]

public class HooshvareUserShortcutAppService : SufiApplicationService, IHooshvareUserShortcutAppService

{

    protected IHooshvareDefinitionRepository Repository { get; }

    protected HooshvareAvailabilityChecker AvailabilityChecker { get; }

    protected ISettingsStore SettingsStore { get; }

    protected IStringLocalizerFactory LocalizerFactory { get; }



    public HooshvareUserShortcutAppService(

        IHooshvareDefinitionRepository repository,

        HooshvareAvailabilityChecker availabilityChecker,

        ISettingsStore settingsStore,

        IStringLocalizerFactory localizerFactory)

    {

        Repository = repository;

        AvailabilityChecker = availabilityChecker;

        SettingsStore = settingsStore;

        LocalizerFactory = localizerFactory;

        LocalizationResource = typeof(AIHooshvareResource);

    }



    public virtual async Task<HooshvareUserShortcutsDto> GetMyAsync(

        string hooshvareKey,

        CancellationToken cancellationToken = default)

    {

        var definition = await FindAvailableDefinitionAsync(hooshvareKey, cancellationToken);

        if (definition == null)

        {

            return new HooshvareUserShortcutsDto

            {

                HooshvareKey = hooshvareKey ?? string.Empty,

                IsCustomized = false,

                Prompts = []

            };

        }



        return await BuildDtoAsync(definition, cancellationToken);

    }



    public virtual async Task<HooshvareUserShortcutsDto> ReplaceAsync(

        ReplaceHooshvareUserShortcutsInput input,

        CancellationToken cancellationToken = default)

    {

        var definition = await GetAvailableDefinitionAsync(input.HooshvareKey, cancellationToken);

        var prompts = ValidatePrompts(input.Prompts);

        await SaveStoredAsync(definition.Key!, prompts, cancellationToken);

        return await BuildDtoAsync(definition, cancellationToken);

    }



    public virtual async Task<HooshvareUserShortcutsDto> ResetAsync(

        ResetHooshvareUserShortcutsInput input,

        CancellationToken cancellationToken = default)

    {

        var definition = await GetAvailableDefinitionAsync(input.HooshvareKey, cancellationToken);

        var userId = CurrentUser.Id ?? throw new BusinessException(AIHooshvareErrorCodes.NotAuthenticated);

        cancellationToken.ThrowIfCancellationRequested();

        await SettingsStore.DeleteAsync(

            HooshvareUserShortcutList.SettingName(definition.Key!),

            UserSettingValueProvider.ProviderName,

            userId.ToString());

        return await BuildDtoAsync(definition, cancellationToken);

    }



    private async Task<HooshvareDefinition> GetAvailableDefinitionAsync(

        string hooshvareKey,

        CancellationToken cancellationToken)

    {

        var definition = await FindAvailableDefinitionAsync(hooshvareKey, cancellationToken);

        if (definition != null)

        {

            return definition;

        }



        throw new BusinessException(AIHooshvareErrorCodes.HooshvareNotFound)

            .WithData("Key", hooshvareKey)

            .WithData("TenantId", CurrentTenant.Id ?? (object)string.Empty);

    }



    /// <summary>
    /// Reads a hooshvare the current user can use. Returns null when the key is missing,
    /// hidden, or unavailable so the composer can show an empty shortcut list.
    /// </summary>
    private async Task<HooshvareDefinition?> FindAvailableDefinitionAsync(

        string hooshvareKey,

        CancellationToken cancellationToken)

    {

        Check.NotNullOrWhiteSpace(hooshvareKey, nameof(hooshvareKey));

        Check.Length(hooshvareKey, nameof(hooshvareKey), HooshvareConsts.MaxKeyLength);



        cancellationToken.ThrowIfCancellationRequested();

        var definition = await Repository.FindByKeyAsync(hooshvareKey.Trim(), CurrentTenant.Id, cancellationToken);

        if (definition == null

            || definition.IsDeleted

            || string.IsNullOrWhiteSpace(definition.Key)

            || PlatformHooshvareKeys.IsHiddenFromAdminCatalog(definition.Key)

            || !await AvailabilityChecker.IsAvailableAsync(definition))

        {

            return null;

        }



        return definition;

    }



    private async Task<HooshvareUserShortcutsDto> BuildDtoAsync(

        HooshvareDefinition definition,

        CancellationToken cancellationToken)

    {

        var stored = await GetStoredAsync(definition.Key!, cancellationToken);

        var prompts = stored ?? ResolveDefaults(definition);

        return new HooshvareUserShortcutsDto

        {

            HooshvareKey = definition.Key!,

            IsCustomized = stored != null,

            Prompts = prompts

        };

    }



    private List<string> ResolveDefaults(HooshvareDefinition definition)

    {

        return HooshvareShortcutPromptsDocument

            .Resolve(definition.ShortcutPromptsJson, CultureInfo.CurrentUICulture.Name, LocalizerFactory)

            .Where(item => !string.IsNullOrWhiteSpace(item))

            .Select(item => item.Trim())

            .Distinct(StringComparer.Ordinal)

            .Take(HooshvareConsts.MaxUserShortcutsPerHooshvare)

            .ToList();

    }



    private async Task<List<string>?> GetStoredAsync(string hooshvareKey, CancellationToken cancellationToken)

    {

        var userId = CurrentUser.Id;

        if (!userId.HasValue)

        {

            return null;

        }



        cancellationToken.ThrowIfCancellationRequested();

        var json = await SettingsStore.GetOrNullAsync(

            HooshvareUserShortcutList.SettingName(hooshvareKey),

            UserSettingValueProvider.ProviderName,

            userId.Value.ToString());

        cancellationToken.ThrowIfCancellationRequested();



        return HooshvareUserShortcutList.TryParse(json, out var items) ? items : null;

    }



    private async Task SaveStoredAsync(

        string hooshvareKey,

        List<string> prompts,

        CancellationToken cancellationToken)

    {

        var userId = CurrentUser.Id ?? throw new BusinessException(AIHooshvareErrorCodes.NotAuthenticated);

        var json = HooshvareUserShortcutList.Serialize(prompts);

        if (json.Length > SettingConsts.MaxValueLengthValue)

        {

            throw new BusinessException(AIHooshvareErrorCodes.UserShortcutStorageFull);

        }



        cancellationToken.ThrowIfCancellationRequested();

        await SettingsStore.SetAsync(

            HooshvareUserShortcutList.SettingName(hooshvareKey),

            json,

            UserSettingValueProvider.ProviderName,

            userId.ToString());

    }



    private static List<string> ValidatePrompts(IEnumerable<string>? prompts)

    {

        var result = new List<string>();

        if (prompts == null)

        {

            return result;

        }



        foreach (var prompt in prompts)

        {

            var text = prompt?.Trim() ?? string.Empty;

            if (text.Length == 0)

            {

                continue;

            }



            if (text.Length > HooshvareConsts.MaxUserShortcutPromptLength)

            {

                throw new BusinessException(AIHooshvareErrorCodes.InvalidUserShortcut)

                    .WithData("MaxLength", HooshvareConsts.MaxUserShortcutPromptLength);

            }



            if (result.Exists(existing => string.Equals(existing, text, StringComparison.OrdinalIgnoreCase)))

            {

                continue;

            }



            if (result.Count >= HooshvareConsts.MaxUserShortcutsPerHooshvare)

            {

                throw new BusinessException(AIHooshvareErrorCodes.UserShortcutLimitReached)

                    .WithData("MaxCount", HooshvareConsts.MaxUserShortcutsPerHooshvare);

            }



            result.Add(text);

        }



        return result;

    }

}

