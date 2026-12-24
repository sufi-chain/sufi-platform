using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiCMS.Hooshvare;

/// <summary>
/// Resolves the runtime <c>HooshvareId</c> for a CMS Hooshvare key for the current tenant, honoring
/// the per-tenant setting override. The setting default is the stable key, so absent an override
/// the platform resolver resolves the tenant-scoped definition. Mirrors HelpDesk's per-project
/// override semantics without a per-entity table.
/// </summary>
public class SufiCMSHooshvareResolver : ISufiCMSHooshvareResolver, ITransientDependency
{
    protected IPlatformHooshvareResolver? PlatformResolver { get; }
    protected ISettingProvider SettingProvider { get; }

    public SufiCMSHooshvareResolver(IPlatformHooshvareResolver platformResolver, ISettingProvider settingProvider)
    {
        PlatformResolver = platformResolver;
        SettingProvider = settingProvider;
    }

    public SufiCMSHooshvareResolver(IServiceProvider serviceProvider, ISettingProvider settingProvider)
    {
        PlatformResolver = serviceProvider.GetService<IPlatformHooshvareResolver>();
        SettingProvider = settingProvider;
    }

    /// <summary>Setting name for the given hooshvare key (e.g. <c>SufiCMS.Hooshvare.SiteBuilder</c>).</summary>
    public static string GetSettingName(string hooshvareKey) => hooshvareKey switch
    {
        SufiCMSHooshvareKeys.SiteBuilder => CMSSettings.HooshvareSiteBuilder,
        SufiCMSHooshvareKeys.Writer => CMSSettings.HooshvareWriter,
        SufiCMSHooshvareKeys.SiteOps => CMSSettings.HooshvareSiteOps,
        _ => throw new ArgumentException($"Unknown CMS hooshvare key: {hooshvareKey}", nameof(hooshvareKey))
    };

    /// <summary>
    /// Returns the runtime <c>HooshvareId</c> for <paramref name="hooshvareKey"/> for the current tenant.
    /// The stored setting value may be either a stable key or a runtime Guid.
    /// </summary>
    public virtual async Task<Guid> ResolveRuntimeIdAsync(string hooshvareKey, CancellationToken cancellationToken = default)
    {
        var settingName = GetSettingName(hooshvareKey);
        var configured = await SettingProvider.GetOrNullAsync(settingName);

        if (PlatformResolver == null)
        {
            return Guid.Empty;
        }

        if (string.IsNullOrWhiteSpace(configured))
        {
            return await PlatformResolver.GetRuntimeIdByKeyAsync(hooshvareKey, cancellationToken);
        }

        if (Guid.TryParse(configured, out var runtimeId))
        {
            return runtimeId;
        }

        return await PlatformResolver.GetRuntimeIdByKeyAsync(configured, cancellationToken);
    }

    public virtual async Task<PlatformHooshvareRuntimeDto> ResolveRuntimeDefinitionAsync(string hooshvareKey, CancellationToken cancellationToken = default)
    {
        if (PlatformResolver == null)
        {
            throw new BusinessException("SufiCMS:HooshvareUnavailable");
        }

        var settingName = GetSettingName(hooshvareKey);
        var configured = await SettingProvider.GetOrNullAsync(settingName);

        var effectiveKey = string.IsNullOrWhiteSpace(configured) || Guid.TryParse(configured, out _)
            ? hooshvareKey
            : configured;

        return await PlatformResolver.GetRuntimeDefinitionByKeyAsync(effectiveKey, cancellationToken);
    }
}
