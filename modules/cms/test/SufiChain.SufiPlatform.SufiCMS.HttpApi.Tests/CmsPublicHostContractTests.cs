using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Controllers;
using SufiChain.SufiPlatform.SufiCMS.Delivery;
using SufiChain.SufiPlatform.SufiCMS.Settings;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsPublicHostContractTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void Tenant_sites_setting_defaults_off()
    {
        var settings = new Dictionary<string, SettingDefinition>();
        var contextType = typeof(SettingDefinition).Assembly.GetType("Volo.Abp.Settings.SettingDefinitionContext");
        Assert.NotNull(contextType);
        var context = (ISettingDefinitionContext)Activator.CreateInstance(contextType!, settings)!;
        new CMSSettingDefinitionProvider().Define(context);
        var setting = settings[CMSSettings.PublicHostTenantSites];
        setting.DefaultValue.ShouldBe("false");
        setting.IsInherited.ShouldBeTrue();
        setting.Providers.ShouldContain(GlobalSettingValueProvider.ProviderName);
        setting.Providers.ShouldNotContain(TenantSettingValueProvider.ProviderName);
    }

    [Fact]
    public void Public_host_options_default_to_the_production_base_domain()
    {
        var options = new CmsPublicHostOptions();
        options.BaseDomain.ShouldBe("sufichain.com");
        options.Scheme.ShouldBe("https");
        options.StageHost.ShouldBeNull();
        options.MainHost.ShouldBeNull();
        options.MapCacheSeconds.ShouldBe(60);
        options.DnsLookupSeconds.ShouldBe(0);
        CmsScheduleFreshness.PublishedMaxAgeSeconds.ShouldBe(60);
    }

    [Fact]
    public void Flag_off_keeps_today_and_does_not_reject_an_unknown_host()
    {
        var decision = Resolve(enabled: false, "other.example.com", Records());
        decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Disabled);
        CmsPublicHostDirectory.ShouldReject(decision).ShouldBeFalse();
        CmsPublicHostDirectory.SubdomainToCustom(decision, "/about").ShouldBeNull();
    }

    [Fact]
    public void Omitted_host_stays_on_the_host_site()
    {
        var decision = Resolve(enabled: true, null, Records());
        decision.Kind.ShouldBe(CmsPublicHostDecisionKind.HostSite);
        CmsPublicHostDirectory.ShouldReject(decision).ShouldBeFalse();
    }

    [Fact]
    public void Unknown_host_is_rejected_only_when_a_host_is_supplied()
    {
        var decision = Resolve(enabled: true, "unknown.example.com", Records());
        decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Unknown);
        CmsPublicHostDirectory.ShouldReject(decision).ShouldBeTrue();
    }

    [Fact]
    public void Unverified_domain_does_not_resolve()
    {
        var decision = Resolve(enabled: true, "pending.example.com", Records());
        CmsPublicHostDirectory.ShouldReject(decision).ShouldBeTrue();
    }

    [Fact]
    public void Tenant_a_host_never_selects_tenant_b()
    {
        var decision = Resolve(enabled: true, "acme.sufichain.com", Records());
        decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Tenant);
        decision.TenantId.ShouldBe(TenantA);
        decision.TenantId.ShouldNotBe(TenantB);

        var custom = Resolve(enabled: true, "acme.example.com", Records());
        custom.TenantId.ShouldBe(TenantA);
        custom.IsSubdomain.ShouldBeFalse();

        var other = Resolve(enabled: true, "beta.sufichain.com", Records());
        other.TenantId.ShouldBe(TenantB);
    }

    [Fact]
    public void Subdomain_redirects_to_the_verified_custom_domain()
    {
        var decision = Resolve(enabled: true, "acme.sufichain.com", Records());
        var redirect = CmsPublicHostDirectory.SubdomainToCustom(decision, "/about");
        redirect.ShouldNotBeNull();
        redirect!.ToPath.ShouldBe("https://acme.example.com/about");
        redirect.StatusCode.ShouldBe(301);

        var alreadyCustom = Resolve(enabled: true, "acme.example.com", Records());
        CmsPublicHostDirectory.SubdomainToCustom(alreadyCustom, "/about").ShouldBeNull();
        alreadyCustom.PublicOrigin.ShouldBe("https://acme.example.com");
    }

    [Fact]
    public void Host_site_path_on_a_tenant_host_redirects_to_the_main_origin()
    {
        var decision = Resolve(enabled: true, "beta.sufichain.com", Records());
        var redirect = CmsPublicHostDirectory.HostSitePath(decision, "/pricing", hostHasContent: true);
        redirect.ShouldNotBeNull();
        redirect!.ToPath.ShouldBe("https://sufichain.com/pricing");
        CmsPublicHostDirectory.HostSitePath(decision, "/pricing", hostHasContent: false).ShouldBeNull();
    }

    [Fact]
    public void Stage_main_host_is_the_redirect_target_when_configured()
    {
        var decision = CmsPublicHostDirectory.Resolve(
            true,
            "acme.sufichain.com",
            "sufichain.com",
            "stage.sufichain.com",
            "https",
            Records(),
            "stage.sufichain.com");
        decision.Kind.ShouldBe(CmsPublicHostDecisionKind.Tenant);
        CmsPublicHostDirectory.HostSitePath(decision, "/pricing", true)!.ToPath.ShouldBe("https://stage.sufichain.com/pricing");
        var stage = CmsPublicHostDirectory.Resolve(true, "stage.sufichain.com", "sufichain.com", "stage.sufichain.com", "https", Records());
        stage.Kind.ShouldBe(CmsPublicHostDecisionKind.HostSite);
    }

    [Fact]
    public void Platform_names_are_not_custom_domains()
    {
        CmsPublicHostDirectory.IsCustomDomain("sufichain.com", "sufichain.com", "stage.sufichain.com").ShouldBeFalse();
        CmsPublicHostDirectory.IsCustomDomain("www.sufichain.com", "sufichain.com", null).ShouldBeFalse();
        CmsPublicHostDirectory.IsCustomDomain("acme.sufichain.com", "sufichain.com", null).ShouldBeFalse();
        CmsPublicHostDirectory.IsCustomDomain("stage.sufichain.com", "sufichain.com", "stage.sufichain.com").ShouldBeFalse();
        CmsPublicHostDirectory.IsCustomDomain("acme.example.com", "sufichain.com", "stage.sufichain.com").ShouldBeTrue();
        CmsPublicHostDirectory.IsCustomDomain("not a host", "sufichain.com", null).ShouldBeFalse();
    }

    [Fact]
    public void Tenant_label_prefers_the_primary_subdomain()
    {
        CmsPublicHostDirectory.TenantLabel("Acme", "beta").ShouldBe("acme");
        CmsPublicHostDirectory.TenantLabel(null, "Beta").ShouldBe("beta");
        CmsPublicHostDirectory.TenantLabel(null, "not a label").ShouldBeNull();
    }

    [Fact]
    public void Stamp_epoch_changes_when_the_clock_crosses_expiry_or_publish()
    {
        var publish = new DateTime(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
        var expiry = new DateTime(2026, 10, 30, 13, 0, 0, DateTimeKind.Utc);
        var boundaries = new[] { publish, expiry };
        CmsScheduleFreshness.EpochToken(publish.AddMinutes(-1), boundaries).ShouldBe("0");
        CmsScheduleFreshness.EpochToken(publish, boundaries).ShouldBe(publish.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
        CmsScheduleFreshness.EpochToken(expiry, boundaries).ShouldBe(expiry.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
        CmsScheduleFreshness.Next(publish, boundaries).ShouldBe(expiry);
        CmsScheduleFreshness.Next(expiry, boundaries).ShouldBeNull();
    }

    [Fact]
    public void Cache_control_never_extends_past_the_next_schedule_boundary()
    {
        var now = new DateTime(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
        CmsScheduleFreshness.CapMaxAge(60, now, now.AddSeconds(30)).ShouldBe(30);
        CmsScheduleFreshness.CapMaxAge(60, now, now.AddMinutes(5)).ShouldBe(60);
        CmsScheduleFreshness.CapMaxAge(60, now, now.AddMilliseconds(400)).ShouldBe(0);
        CmsScheduleFreshness.CapMaxAge(60, now, null).ShouldBe(60);
        CmsScheduleFreshness.CacheControl(60, now, now.AddSeconds(15)).ShouldBe("public, max-age=15");
    }

    [Fact]
    public void Canonical_rewrite_never_keeps_another_tenants_host()
    {
        var origin = "https://acme.example.com";
        var allowed = new[] { "acme.sufichain.com", "acme.example.com" };
        CmsPublicOrigin.Rewrite("https://beta.example.com/pricing?x=1", origin, allowed)
            .ShouldBe("https://acme.example.com/pricing?x=1");
        CmsPublicOrigin.Rewrite("https://acme.sufichain.com/about", origin, allowed)
            .ShouldBe("https://acme.example.com/about");
        CmsPublicOrigin.Rewrite("/blog", origin, allowed).ShouldBe("https://acme.example.com/blog");
        CmsCustomDomainVerification.Matches(new[] { "suficms-verify=abc" }, "abc").ShouldBeTrue();
        CmsCustomDomainVerification.Matches(new[] { "other" }, "abc").ShouldBeFalse();
    }

    [Fact]
    public void Bundle_and_stamp_accept_a_host()
    {
        var bundle = typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetBundleAsync));
        bundle.ShouldNotBeNull();
        bundle!.GetParameters().Select(parameter => parameter.Name).ShouldBe(new[] { "culture", "host" });
        var stamp = typeof(ICmsDeliveryAppService).GetMethod(nameof(ICmsDeliveryAppService.GetStampAsync));
        stamp!.GetParameters().Single().Name.ShouldBe("host");
        typeof(CmsDeliveryController).GetMethod(nameof(CmsDeliveryController.GetBundleAsync))!
            .GetParameters().Select(parameter => parameter.Name).ShouldBe(new[] { "culture", "host" });
        typeof(CmsDeliveryController).GetMethod(nameof(CmsDeliveryController.GetDeliveryStampAsync))!
            .GetParameters().Single().Name.ShouldBe("host");
    }

    private static CmsPublicHostDecision Resolve(bool enabled, string? host, IReadOnlyList<CmsPublicHostTenantRecord> tenants) =>
        CmsPublicHostDirectory.Resolve(enabled, host, "sufichain.com", null, "https", tenants);

    private static IReadOnlyList<CmsPublicHostTenantRecord> Records() =>
        new[]
        {
            new CmsPublicHostTenantRecord
            {
                Id = TenantA,
                Label = "acme",
                VerifiedHosts = new[] { "acme.example.com" }
            },
            new CmsPublicHostTenantRecord
            {
                Id = TenantB,
                Label = "beta",
                VerifiedHosts = Array.Empty<string>()
            }
        };
}
