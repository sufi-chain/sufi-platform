using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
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

namespace SufiChain.SufiPlatform.SufiCom.Configuration;

[RequiresFeature(SufiComFeatures.Names.Enable)]
[Authorize(SufiComPermissions.Admin.Configuration.Manage)]
public class SmsProviderConfigurationAppService : SufiApplicationService, ISmsProviderConfigurationAppService
{
    protected ISettingManager SettingManager { get; }
    protected ProviderRegistry ProviderRegistry { get; }
    protected IStringLocalizer<SufiComResource> Localizer { get; }

    public SmsProviderConfigurationAppService(
        ISettingManager settingManager,
        ProviderRegistry providerRegistry,
        IStringLocalizer<SufiComResource> localizer)
    {
        SettingManager = settingManager;
        ProviderRegistry = providerRegistry;
        Localizer = localizer;
    }

    public virtual async Task<SmsProviderConfigurationDto?> GetConfigurationAsync()
    {
        await CheckFeatureAsync();

        var providerCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.SmsChannel.ProviderCode);
        if (providerCode.IsNullOrWhiteSpace())
        {
            return null;
        }

        var provider = ProviderRegistry.GetSmsProviderByCode(providerCode);
        if (provider == null)
        {
            return new SmsProviderConfigurationDto
            {
                ProviderCode = providerCode,
                IsProviderInstalled = false,
                IsEnabled = await ChannelProviderSettingsHelper.IsEnabledAsync(
                    SettingProvider,
                    SufiComSettingNames.SmsChannel.Enabled)
            };
        }

        var fields = await provider.GetRequiredSettingsAsync();
        var dto = new SmsProviderConfigurationDto
        {
            ProviderCode = providerCode,
            IsProviderInstalled = true,
            IsEnabled = await ChannelProviderSettingsHelper.IsEnabledAsync(
                SettingProvider,
                SufiComSettingNames.SmsChannel.Enabled)
        };

        foreach (var field in fields)
        {
            var value = await SettingProvider.GetOrNullAsync(SufiComSettingNames.SmsChannel.Setting(field.Key));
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

    public virtual async Task<SmsProviderConfigurationDto> UpdateConfigurationAsync(UpdateSmsProviderConfigurationDto input)
    {
        await CheckFeatureAsync();

        var provider = ProviderRegistry.GetSmsProviderByCode(input.ProviderCode);
        if (provider == null)
        {
            throw new UserFriendlyException(Localizer["Communication:ProviderNotFound", input.ProviderCode]);
        }

        var fields = await provider.GetRequiredSettingsAsync();
        var sensitiveKeys = fields.Where(field => field.IsSensitive).Select(field => field.Key).ToHashSet();

        await SetBoolAsync(SufiComSettingNames.SmsChannel.Enabled, input.IsEnabled);
        await SetAsync(SufiComSettingNames.SmsChannel.ProviderCode, input.ProviderCode);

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

            await SetAsync(SufiComSettingNames.SmsChannel.Setting(key), stringValue);
        }

        return (await GetConfigurationAsync())!;
    }

    public virtual async Task<List<SmsProviderInfoDto>> GetAvailableProvidersAsync()
    {
        var providers = ProviderRegistry.GetAllSmsProviders();
        var providerInfos = new List<SmsProviderInfoDto>();

        foreach (var provider in providers)
        {
            var capabilities = await provider.GetCapabilitiesAsync();
            var metadata = await provider.GetMetadataAsync();
            var requiredSettings = await provider.GetRequiredSettingsAsync();

            providerInfos.Add(new SmsProviderInfoDto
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

    /// <summary>
    /// Admin connectivity check. Permission <c>SufiCom.Admin.Configuration.Test</c>.
    /// Sends <see cref="ISmsChannel.SendAsync"/> (peer-to-peer, Kavenegar send, SMS.ir bulk).
    /// Login OTP uses <see cref="ISmsOtpChannel.SendOtpAsync"/> instead (provider transactional OTP routes).
    /// </summary>
    [Authorize(SufiComPermissions.Admin.Configuration.Test)]
    public virtual async Task<TestSmsResultDto> TestProviderAsync(TestSmsProviderDto input)
    {
        try
        {
            var providerTemplate = ProviderRegistry.GetSmsProviderByCode(input.ProviderCode);
            if (providerTemplate == null)
            {
                return new TestSmsResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:ProviderNotFound", input.ProviderCode]
                };
            }

            var fields = await providerTemplate.GetRequiredSettingsAsync();
            var settings = await BuildTestSettingsAsync(input, fields);

            var provider = LazyServiceProvider.GetRequiredService(providerTemplate.GetType()) as ISmsChannel;
            if (provider == null)
            {
                return new TestSmsResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:ProviderNotFound", input.ProviderCode]
                };
            }

            provider.Configure(settings);

            // The OTP route can be unconfigured (no template or OTP sender line) while plain sending works.
            // Report that on its own so it never reads as a plain-send failure, and never blocks the plain test.
            var otpChannel = input.UseOtpRoute ? provider as ISmsOtpChannel : null;
            var otpConfigurationError = otpChannel?.GetOtpConfigurationError();
            if (otpConfigurationError != null)
            {
                return new TestSmsResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:TestSmsFailed"],
                    ErrorDetails = Localizer[SufiComDomainErrorCodes.OtpRouteNotConfigured].Value + " " +
                                   Localizer[otpConfigurationError].Value
                };
            }

            var healthCheck = await provider.HealthCheckAsync();
            if (!healthCheck.IsHealthy)
            {
                return new TestSmsResultDto
                {
                    Success = false,
                    Message = Localizer["Communication:TestSmsFailed"],
                    ErrorDetails = OtpFailureMessages.Localize(Localizer, healthCheck.Message)
                };
            }

            var testMessage = new SmsMessage
            {
                Phone = input.TestPhoneNumber,
                Content = input.TestMessage,
                Priority = MessagePriority.High
            };

            SmsDeliveryResult result;
            if (otpChannel != null)
            {
                var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(CultureInfo.InvariantCulture);
                result = await otpChannel.SendOtpAsync(new OtpMessage
                {
                    Phone = input.TestPhoneNumber,
                    Code = code,
                    Purpose = OtpPurposes.Verification,
                    Content = code + " " + input.TestMessage,
                    IdempotencyKey = Guid.NewGuid().ToString("N")
                });
            }
            else
            {
                result = await provider.SendAsync(testMessage);
            }

            return new TestSmsResultDto
            {
                Success = result.Success,
                Message = result.Success
                    ? Localizer["Communication:TestSmsSuccess"]
                    : Localizer["Communication:TestSmsFailed"],
                ExternalId = result.ExternalId,
                ErrorDetails = OtpFailureMessages.Localize(Localizer, result.ErrorMessage)
            };
        }
        catch (Exception ex)
        {
            Logger.LogWarning("Test SMS failed. ExceptionType={ExceptionType}", ex.GetType().Name);
            return new TestSmsResultDto
            {
                Success = false,
                Message = Localizer["Communication:TestSmsFailed"],
                ErrorDetails = Localizer["Communication:TestSmsFailed"]
            };
        }
    }

    public virtual async Task DisableProviderAsync()
    {
        await CheckFeatureAsync();
        await SetBoolAsync(SufiComSettingNames.SmsChannel.Enabled, false);
    }

    protected virtual async Task CheckFeatureAsync()
    {
        if (!await FeatureChecker.IsEnabledAsync(SufiComFeatures.Names.Sms))
        {
            throw new BusinessException(SufiComDomainErrorCodes.SmsChannelDisabled);
        }
    }

    protected virtual async Task<Dictionary<string, string>> BuildTestSettingsAsync(
        TestSmsProviderDto input,
        IReadOnlyList<ProviderSettingField> fields)
    {
        var settings = new Dictionary<string, string>();
        var savedProviderCode = await SettingProvider.GetOrNullAsync(SufiComSettingNames.SmsChannel.ProviderCode);

        if (savedProviderCode == input.ProviderCode)
        {
            var savedSettings = await ChannelProviderSettingsHelper.ReadProviderSettingsAsync(
                SettingProvider,
                SufiComSettingNames.SmsChannel.Setting,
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

    protected virtual Task SetBoolAsync(string name, bool value)
    {
        return SetAsync(name, value.ToString().ToLowerInvariant());
    }

    protected virtual Task SetAsync(string name, string? value)
    {
        return SettingManager.SetForTenantOrGlobalAsync(CurrentTenant.Id, name, value);
    }
}
