using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.SufiCom.Features;
using SufiChain.SufiPlatform.SufiCom.Settings;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

public class OwnedMailboxSettingsTests
{
    [Fact]
    public async Task TenantWithoutInboundRows_DoesNotUseGlobalMailbox()
    {
        var tenantId = Guid.NewGuid();
        var store = GlobalMailbox();
        var settings = await ReadAsync(store, tenantId);

        settings.IsInboundConfigured.ShouldBeFalse();
        settings.InboundHost.ShouldBeNull();
        settings.InboundPassword.ShouldBeNull();
    }

    [Fact]
    public async Task HostGlobalMailbox_PolledOnlyByHost()
    {
        var store = GlobalMailbox();
        var host = await ReadAsync(store, tenantId: null);
        var other = await ReadAsync(store, Guid.NewGuid());

        host.IsInboundConfigured.ShouldBeTrue();
        host.InboundUserName.ShouldBe("no-reply@sufichain.com");
        other.IsInboundConfigured.ShouldBeFalse();
    }

    [Fact]
    public async Task EmailChannelFeatureOff_IsNotInboundConfigured()
    {
        var logger = new ListLogger();
        var settings = await ReadAsync(GlobalMailbox(), tenantId: null, emailChannel: false, logger);

        settings.IsInboundConfigured.ShouldBeFalse();
        settings.InboundPassword.ShouldBeNull();
        settings.InboundHost.ShouldBe("mail.sufichain.com");
        logger.Entries.ShouldContain(entry => entry.Contains(SufiComFeatures.Names.EmailChannel, StringComparison.Ordinal));
    }

    [Fact]
    public void HostPoller_ReplyOwnedByTenant_DoesNotOpenHostSession()
    {
        var tenant = Guid.NewGuid();
        InboundReplyOwnership.MayOpenSessionHere(pollerTenantId: null, owningTenantId: tenant).ShouldBeFalse();
        InboundReplyOwnership.MayOpenSessionHere(tenant, tenant).ShouldBeTrue();
        InboundReplyOwnership.MayOpenSessionHere(null, null).ShouldBeTrue();
    }

    private static Dictionary<string, string> GlobalMailbox() => new()
    {
        [Key(SufiComSettingNames.EmailChannel.InboundEnabled, "G", null)] = "true",
        [Key(SufiComSettingNames.EmailChannel.InboundHost, "G", null)] = "mail.sufichain.com",
        [Key(SufiComSettingNames.EmailChannel.InboundPort, "G", null)] = "993",
        [Key(SufiComSettingNames.EmailChannel.InboundProtocol, "G", null)] = "Imap",
        [Key(SufiComSettingNames.EmailChannel.InboundUseSsl, "G", null)] = "true",
        [Key(SufiComSettingNames.EmailChannel.InboundUserName, "G", null)] = "no-reply@sufichain.com",
        [Key(SufiComSettingNames.EmailChannel.InboundPassword, "G", null)] = "secret"
    };

    private static Task<EmailChannelConnectorRuntimeSettings> ReadAsync(Dictionary<string, string> store, Guid? tenantId) =>
        ReadAsync(store, tenantId, emailChannel: true, NullLogger<EmailChannelConnectorSettingsReader>.Instance);

    private static async Task<EmailChannelConnectorRuntimeSettings> ReadAsync(
        Dictionary<string, string> store,
        Guid? tenantId,
        bool emailChannel,
        ILogger<EmailChannelConnectorSettingsReader> logger)
    {
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);
        var manager = Substitute.For<ISettingManager>();
        manager.GetOrNullAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<bool>())
            .Returns(call =>
            {
                var key = Key(call.ArgAt<string>(0), "G", null);
                return store.TryGetValue(key, out var value) ? value : null;
            });
        manager.GetOrNullForTenantAsync(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<bool>())
            .Returns(call =>
            {
                var key = Key(call.ArgAt<string>(0), "T", call.ArgAt<Guid>(1).ToString());
                return store.TryGetValue(key, out var value) ? value : null;
            });
        var provider = Substitute.For<ISettingProvider>();
        provider.GetOrNullAsync(Arg.Any<string>()).Returns(call =>
            call.Arg<string>() == SufiComSettingNames.EmailChannel.Enabled ? "true" : null);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(SufiComFeatures.Names.EmailChannel).Returns(emailChannel);
        var encryption = Substitute.For<IStringEncryptionService>();
        var reader = new EmailChannelConnectorSettingsReader(
            provider,
            features,
            encryption,
            new OwnedMailboxSettings(manager, tenant),
            tenant,
            logger);
        return await reader.GetAsync();
    }

    private static string Key(string name, string provider, string? providerKey) =>
        name + "|" + provider + "|" + (providerKey ?? "");

    private sealed class ListLogger : ILogger<EmailChannelConnectorSettingsReader>
    {
        public List<string> Entries { get; } = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose()
            {
            }
        }
    }
}
