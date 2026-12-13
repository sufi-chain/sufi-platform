using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCom.Channels;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Permissions;
using SufiChain.SufiPlatform.SufiCom.Settings;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp;
using Volo.Abp.Settings;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

[RequiresFeature(SufiComFeatures.Names.Enable)]
[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public class VoiceProviderConfigurationAppService : SufiApplicationService, IVoiceProviderConfigurationAppService
{
    protected ISettingManager SettingManager { get; }
    protected ProviderRegistry ProviderRegistry { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public VoiceProviderConfigurationAppService(
        ISettingManager settingManager,
        ProviderRegistry providerRegistry,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingManager = settingManager;
        ProviderRegistry = providerRegistry;
        Localizer = localizer;
    }

    public virtual async Task<VoiceProviderConfigurationDto?> GetConfigurationAsync()
    {
        await CheckFeatureAsync();

        var providerCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.ProviderCode);
        var enabled = await ChannelProviderSettingsHelper.IsEnabledAsync(
            SettingProvider,
            SufiComSettingNames.VoiceChannel.Enabled);
        if (providerCode.IsNullOrWhiteSpace())
        {
            return enabled
                ? new VoiceProviderConfigurationDto { IsEnabled = true }
                : null;
        }

        var provider = ProviderRegistry.GetVoiceProviderByCode(providerCode);
        if (provider == null)
        {
            return new VoiceProviderConfigurationDto
            {
                ProviderCode = providerCode,
                IsEnabled = await ChannelProviderSettingsHelper.IsEnabledAsync(
                    SettingProvider,
                    SufiComSettingNames.VoiceChannel.Enabled)
            };
        }

        var fields = await provider.GetRequiredSettingsAsync();
        var dto = new VoiceProviderConfigurationDto
        {
            ProviderCode = providerCode,
            IsEnabled = await ChannelProviderSettingsHelper.IsEnabledAsync(
                SettingProvider,
                SufiComSettingNames.VoiceChannel.Enabled)
        };

        foreach (var field in fields)
        {
            var value = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.Setting(field.Key));
            if (value.IsNullOrWhiteSpace())
            {
                continue;
            }

            if (field.IsSensitive)
            {
                dto.HasStoredSensitiveSettings = true;
                continue;
            }

            dto.ExtraProperties[field.Key] = value;
        }

        return dto;
    }

    public virtual async Task<VoiceProviderConfigurationDto> UpdateConfigurationAsync(UpdateVoiceProviderConfigurationDto input)
    {
        await CheckFeatureAsync();

        if (!input.IsEnabled && input.ProviderCode.IsNullOrWhiteSpace())
        {
            await SetBoolAsync(SufiComSettingNames.VoiceChannel.Enabled, false);
            return await GetConfigurationAsync() ?? new VoiceProviderConfigurationDto();
        }

        var provider = ProviderRegistry.GetVoiceProviderByCode(input.ProviderCode);
        if (provider == null)
        {
            if (!input.IsEnabled)
            {
                await SetBoolAsync(SufiComSettingNames.VoiceChannel.Enabled, false);
                return await GetConfigurationAsync() ?? new VoiceProviderConfigurationDto();
            }

            throw new AbpValidationException(
            [
                new ValidationResult(
                    Localizer["Communication:VoiceProviderRequired"],
                    [nameof(UpdateVoiceProviderConfigurationDto.ProviderCode)])
            ]);
        }

        var fields = await provider.GetRequiredSettingsAsync();
        if (input.IsEnabled)
        {
            await RejectMissingRequiredFieldsAsync(input, fields);
        }
        var sensitiveKeys = fields.Where(field => field.IsSensitive).Select(field => field.Key).ToHashSet();

        await SetBoolAsync(SufiComSettingNames.VoiceChannel.Enabled, input.IsEnabled);
        await SetAsync(SufiComSettingNames.VoiceChannel.ProviderCode, input.ProviderCode);

        foreach (var (key, value) in input.ExtraProperties)
        {
            if (value == null)
            {
                continue;
            }

            var stringValue = value.ToString()!;
            if (stringValue.IsNullOrWhiteSpace() && sensitiveKeys.Contains(key))
            {
                continue;
            }

            if (sensitiveKeys.Contains(key))
            {
                // ApiKey is isEncrypted. SettingManager encrypts it on save and SettingProvider
                // decrypts it once on read. Encrypting here as well leaves ciphertext in the gateway.
                stringValue = stringValue.Trim();
            }

            await SetAsync(SufiComSettingNames.VoiceChannel.Setting(key), stringValue);
        }

        return (await GetConfigurationAsync())!;
    }

    public virtual async Task<List<VoiceProviderInfoDto>> GetAvailableProvidersAsync()
    {
        var providers = ProviderRegistry.GetAllVoiceProviders();
        var providerInfos = new List<VoiceProviderInfoDto>();

        foreach (var provider in providers)
        {
            var capabilities = await provider.GetCapabilitiesAsync();
            var metadata = await provider.GetMetadataAsync();
            var requiredSettings = await provider.GetRequiredSettingsAsync();

            providerInfos.Add(new VoiceProviderInfoDto
            {
                ProviderCode = provider.ProviderCode,
                ProviderName = metadata.DisplayName,
                DisplayName = metadata.DisplayName,
                Description = metadata.Description,
                LogoUrl = metadata.LogoUrl,
                WebsiteUrl = metadata.WebsiteUrl,
                Priority = provider.Priority,
                Capabilities = capabilities,
                IsInstalled = true,
                RequiredSettings = requiredSettings
            });
        }

        return providerInfos.OrderByDescending(provider => provider.Priority).ToList();
    }

    [Authorize(SufiComPermissions.Admin.Configuration.Test)]
    public virtual async Task<TestVoiceResultDto> TestProviderAsync(TestVoiceProviderDto input)
    {
        try
        {
            var providerTemplate = ProviderRegistry.GetVoiceProviderByCode(input.ProviderCode);
            if (providerTemplate == null)
            {
                return new TestVoiceResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:ProviderNotFound", input.ProviderCode]
                };
            }

            var fields = await providerTemplate.GetRequiredSettingsAsync();
            var settings = await BuildTestSettingsAsync(input, fields);

            var provider = LazyServiceProvider.GetRequiredService(providerTemplate.GetType()) as IVoiceChannel;
            if (provider == null)
            {
                return new TestVoiceResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:ProviderNotFound", input.ProviderCode]
                };
            }

            provider.Configure(settings);

            var healthCheck = await provider.HealthCheckAsync();
            if (!healthCheck.IsHealthy)
            {
                return new TestVoiceResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:TestVoiceFailed"],
                    ErrorDetails = OtpFailureMessages.Localize(Localizer, healthCheck.Message)
                };
            }

            var testMessage = new VoiceCallMessage
            {
                Phone = input.TestPhoneNumber,
                Content = input.TestMessage,
                Priority = MessagePriority.High
            };

            var result = await provider.SendAsync(testMessage);

            return new TestVoiceResultDto
            {
                Success = result.Success,
                Message = result.Success
                    ? Localizer["Communication:TestVoiceSuccess"]
                    : Localizer["Communication:TestVoiceFailed"],
                ExternalId = result.ExternalId,
                ErrorDetails = OtpFailureMessages.Localize(Localizer, result.ErrorMessage)
            };
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Test voice call failed.");
            return new TestVoiceResultDto
            {
                Success = false,
                Message = Localizer["Communication:TestVoiceFailed"],
                ErrorDetails = Localizer["Communication:TestVoiceFailed"]
            };
        }
    }

    public virtual async Task DisableProviderAsync()
    {
        await CheckFeatureAsync();
        await SetBoolAsync(SufiComSettingNames.VoiceChannel.Enabled, false);
    }

    protected virtual async Task CheckFeatureAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.VoiceChannel))
        {
            throw new BusinessException(SufiComDomainErrorCodes.VoiceChannelDisabled);
        }
    }

    protected virtual async Task<Dictionary<string, string>> BuildTestSettingsAsync(
        TestVoiceProviderDto input,
        IReadOnlyList<ProviderSettingField> fields)
    {
        var settings = new Dictionary<string, string>();
        var savedProviderCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.ProviderCode);

        if (savedProviderCode == input.ProviderCode)
        {
            var savedSettings = await ChannelProviderSettingsHelper.ReadProviderSettingsAsync(
                SettingProvider,
                SufiComSettingNames.VoiceChannel.Setting,
                fields);

            foreach (var (key, value) in savedSettings)
            {
                settings[key] = value;
            }
        }

        foreach (var (key, value) in input.ExtraProperties)
        {
            if (value == null)
            {
                continue;
            }

            var stringValue = value.ToString()!;
            if (!stringValue.IsNullOrWhiteSpace())
            {
                settings[key] = stringValue;
            }
        }

        return settings;
    }

    protected virtual async Task RejectMissingRequiredFieldsAsync(
        UpdateVoiceProviderConfigurationDto input,
        IReadOnlyList<ProviderSettingField> fields)
    {
        var missing = new List<ValidationResult>();
        var savedProviderCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.ProviderCode);
        foreach (var field in fields.Where(field => field.IsRequired))
        {
            var text = input.ExtraProperties.TryGetValue(field.Key, out var supplied)
                ? supplied?.ToString()
                : null;
            if (!string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (field.IsSensitive && savedProviderCode == input.ProviderCode)
            {
                var stored = await SettingProvider.GetOrNullAsync(SufiComSettingNames.VoiceChannel.Setting(field.Key));
                if (!stored.IsNullOrWhiteSpace())
                {
                    continue;
                }
            }

            missing.Add(new ValidationResult(
                Localizer["Communication:RequiredSetting", field.Key],
                [field.Key]));
        }

        if (missing.Count > 0)
        {
            throw new AbpValidationException(missing);
        }
    }

    protected virtual Task SetBoolAsync(string name, bool value)
    {
        return SetAsync(name, value.ToString().ToLowerInvariant());
    }

    protected virtual Task SetAsync(string name, string? value)
    {
        return SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }
}
