using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.SufiFinance.Wallets;
using SufiChain.SufiPlatform.SufiFinance.Wallets.EntityFrameworkCore;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Settings;
using Volo.Abp.Threading;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

/// <summary>
/// In-memory ZarinPal sandbox. Every request must hit <c>sandbox.zarinpal.com</c>.
/// The merchant id and refund token are fake harness values, never a live merchant.
/// </summary>
public sealed class ZarinPalSandboxScript
{
    public const string FakeMerchantId = "11111111-1111-1111-1111-111111111111";
    public const string FakeRefundToken = "sandbox-refund-token";
    public const string SandboxHost = "https://sandbox.zarinpal.com/";

    private int _authority;
    private int _refId = 5000;

    public List<ZarinPalSandboxCall> Calls { get; } = [];

    public List<(string Authority, long AmountRials)> Unverified { get; } = [];

    public List<ZarinPalSandboxSession> Sessions { get; } = [];

    /// <summary>100 success, 101 already verified, any other code is a definitive failure.</summary>
    public int VerifyCode { get; set; } = 100;

    public bool FailVerify { get; set; }

    public HttpResponseMessage Handle(HttpRequestMessage request)
    {
        var url = request.RequestUri?.ToString() ?? string.Empty;
        var body = request.Content == null
            ? string.Empty
            : AsyncHelper.RunSync(() => request.Content.ReadAsStringAsync());
        Calls.Add(new ZarinPalSandboxCall(
            url,
            body,
            request.Headers.Authorization?.ToString()));

        if (!url.StartsWith(SandboxHost, StringComparison.Ordinal))
        {
            return Json(500, """{"data":{},"errors":{"code":-1,"message":"live endpoint blocked by the sandbox harness"}}""");
        }

        if (url.Contains("/payment/request.json", StringComparison.Ordinal))
        {
            var authority = "A" + Interlocked.Increment(ref _authority).ToString("x35");
            return Json(200, $$"""{"data":{"code":100,"message":"Success","authority":"{{authority}}"},"errors":[]}""");
        }

        if (url.Contains("/payment/verify.json", StringComparison.Ordinal))
        {
            if (FailVerify)
            {
                throw new HttpRequestException("sandbox verify transport failure");
            }

            var refId = Interlocked.Increment(ref _refId);
            if (VerifyCode is 100 or 101)
            {
                return Json(200, $$"""{"data":{"code":{{VerifyCode}},"message":"Verified","ref_id":{{refId}},"card_pan":"000000******0000","card_hash":"sandbox-card-hash","fee_type":"Merchant","fee":0},"errors":[]}""");
            }

            return Json(200, "{\"data\":{\"code\":" + VerifyCode.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"message\":\"Failed\"},\"errors\":{\"code\":" + VerifyCode.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"message\":\"Failed\"}}");
        }

        if (url.Contains("/payment/refund.json", StringComparison.Ordinal))
        {
            return Json(200, """{"data":{"code":100,"message":"Refunded","ref_id":"sandbox-refund-1"},"errors":[]}""");
        }

        if (url.Contains("/payment/unVerified.json", StringComparison.Ordinal))
        {
            return Json(200, JsonSerializer.Serialize(new
            {
                data = new
                {
                    code = 100,
                    message = "Success",
                    authorities = Unverified.Select(item => new
                    {
                        authority = item.Authority,
                        amount = item.AmountRials,
                        callback_url = "https://sandbox.zarinpal.com/cb",
                        referer = string.Empty,
                        date = "2026-11-03"
                    })
                },
                errors = Array.Empty<object>()
            }));
        }

        if (url.Contains("/api/v4/graphql", StringComparison.Ordinal))
        {
            var laterPage = System.Text.RegularExpressions.Regex.IsMatch(body, "\"offset\"\\s*:\\s*[1-9]");
            var sessions = laterPage ? [] : Sessions;
            return Json(200, JsonSerializer.Serialize(new
            {
                data = new
                {
                    Session = sessions.Select(row => new
                    {
                        id = "sandbox-session",
                        status = row.Status,
                        amount = row.AmountRials,
                        authority = row.Authority,
                        reference_id = row.ReferenceId,
                        created_at = row.CreatedAt
                    })
                }
            }));
        }

        return Json(404, """{"data":{},"errors":{"code":-1,"message":"unknown sandbox path"}}""");
    }

    private static HttpResponseMessage Json(int status, string body)
    {
        return new HttpResponseMessage((System.Net.HttpStatusCode)status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
    }
}

public sealed record ZarinPalSandboxCall(string Url, string Body, string? Authorization);

public sealed class ZarinPalSandboxSession
{
    public string Authority { get; init; } = string.Empty;
    public string? ReferenceId { get; init; }
    public long AmountRials { get; init; }
    public string Status { get; init; } = "PAID";
    public string? CreatedAt { get; init; }
}

/// <summary>Records inbox and email envelopes the reconciliation worker publishes.</summary>
public sealed class RecordingNotificationPublisher : INotificationPublisher
{
    public List<NotificationEnvelope> Envelopes { get; } = [];

    public Task PublishAsync(InboxNotificationEto notification) => Task.CompletedTask;

    public Task PublishAsync(
        string title,
        string? body,
        IEnumerable<Guid> userIds,
        InboxNotificationSeverity severity = InboxNotificationSeverity.Info,
        string? category = null,
        string? source = null,
        string? url = null,
        Dictionary<string, string>? data = null) => Task.CompletedTask;

    public Task PublishToAllAsync(
        string title,
        string? body,
        InboxNotificationSeverity severity = InboxNotificationSeverity.Info,
        string? category = null,
        string? source = null,
        string? url = null,
        Dictionary<string, string>? data = null) => Task.CompletedTask;

    public Task PublishAsync(NotificationEnvelope envelope, CancellationToken cancellationToken = default)
    {
        Envelopes.Add(envelope);
        return Task.CompletedTask;
    }
}

public sealed class ZarinPalSandboxHandler : HttpMessageHandler
{
    private readonly ZarinPalSandboxScript _script;

    public ZarinPalSandboxHandler(ZarinPalSandboxScript script)
    {
        _script = script;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(_script.Handle(request));
    }
}

/// <summary>Verified tenant hosts for the callback-origin tests. Not a domain table.</summary>
public sealed class HarnessTenantDomains : ITenantDomainStore
{
    private readonly Dictionary<Guid, string> _hosts = [];

    public void Set(Guid tenantId, string host) => _hosts[tenantId] = host;

    public Task<string?> FindPrimaryHostAsync(Guid tenantId)
    {
        return Task.FromResult(_hosts.TryGetValue(tenantId, out var host) ? host : null);
    }

    public Task<string?> FindTenantNameByHostAsync(string host) => Task.FromResult<string?>(null);

    public Task<IReadOnlyList<TenantPublicHost>> ListPublicHostsAsync()
    {
        var hosts = new List<TenantPublicHost>(_hosts.Count);
        foreach (var pair in _hosts)
        {
            hosts.Add(new TenantPublicHost
            {
                TenantId = pair.Key,
                CustomHosts = [pair.Value],
            });
        }

        return Task.FromResult<IReadOnlyList<TenantPublicHost>>(hosts);
    }
}

/// <summary>Overrides VAT settings for one test without a settings table.</summary>
public sealed class HarnessSettings
{
    private readonly Dictionary<string, string?> _values = new(StringComparer.Ordinal);

    public void Set(string name, string? value) => _values[name] = value;

    public bool TryGet(string name, out string? value) => _values.TryGetValue(name, out value);
}

public sealed class HarnessSettingProvider : ISettingProvider
{
    private readonly HarnessSettings _settings;

    public HarnessSettingProvider(HarnessSettings settings) => _settings = settings;

    public Task<string?> GetOrNullAsync(string name)
    {
        if (_settings.TryGet(name, out var value))
        {
            return Task.FromResult(value);
        }

        return Task.FromResult(name switch
        {
            SufiFinanceSettings.VatEnabled => "true",
            SufiFinanceSettings.VatPercent => "10",
            SufiFinanceSettings.DefaultCurrencyCode => "IRR",
            SufiFinanceSettings.DisplayCurrencyCode => "IRT",
            _ => (string?)null
        });
    }

    public async Task<List<SettingValue>> GetAllAsync(string[] names)
    {
        var result = new List<SettingValue>(names.Length);
        foreach (var name in names)
        {
            result.Add(new SettingValue(name, await GetOrNullAsync(name)));
        }

        return result;
    }

    public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(new List<SettingValue>());
}

public sealed class HarnessDistributedLock : IAbpDistributedLock
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _gates = new();

    public async Task<IAbpDistributedLockHandle?> TryAcquireAsync(
        string name,
        TimeSpan timeout = default,
        CancellationToken cancellationToken = default)
    {
        var gate = _gates.GetOrAdd(name, _ => new SemaphoreSlim(1, 1));
        var wait = timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(50) : timeout;
        if (!await gate.WaitAsync(wait, cancellationToken))
        {
            return null;
        }

        return new Handle(gate);
    }

    private sealed class Handle : IAbpDistributedLockHandle
    {
        private readonly SemaphoreSlim _gate;

        public Handle(SemaphoreSlim gate) => _gate = gate;

        public ValueTask DisposeAsync()
        {
            _gate.Release();
            return ValueTask.CompletedTask;
        }
    }
}

public sealed class NoAccountingPostingRuleLookup : SufiChain.SufiPlatform.SufiFinance.Accounting.IAccountingPostingRuleLookup
{
    public Task<bool> HasActiveRuleAsync(string ruleKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}

public sealed class UnusedExchangeRateLookup : IExchangeRateLookup
{
    public Task<decimal?> FindManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("The sandbox harness invoices are IRR and do not reprice foreign lines.");
    }

    public Task<decimal?> FindHostManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("The sandbox harness invoices are IRR and do not reprice foreign lines.");
    }
}

internal static class SqliteSchema
{
    public static void Create(DbContext context)
    {
        var script = context.Database.GenerateCreateScript()
            .Replace("[", "\"", StringComparison.Ordinal)
            .Replace("]", "\"", StringComparison.Ordinal);
        var connection = context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            connection.Open();
        }

        foreach (var statement in Split(script))
        {
            using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    private static IEnumerable<string> Split(string script)
    {
        var builder = new StringBuilder();
        foreach (var line in script.Split('\n'))
        {
            builder.AppendLine(line);
            if (line.TrimEnd().EndsWith(';'))
            {
                var statement = builder.ToString().Trim();
                builder.Clear();
                if (statement.Length > 0)
                {
                    yield return statement;
                }
            }
        }

        var tail = builder.ToString().Trim();
        if (tail.Length > 0)
        {
            yield return tail;
        }
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(Volo.Abp.Application.AbpDddApplicationModule),
    typeof(Volo.Abp.Security.AbpSecurityModule),
    typeof(AbpSettingsModule),
    typeof(SufiEventBusAbstractionsModule),
    typeof(SufiFinancePaymentsApplicationContractsModule),
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(SufiFinanceWalletsApplicationContractsModule),
    typeof(SufiFinancePaymentsEntityFrameworkCoreModule),
    typeof(SufiFinanceInvoicingEntityFrameworkCoreModule),
    typeof(SufiFinanceWalletsEntityFrameworkCoreModule),
    typeof(SufiFinanceShaparakZarinPalProviderModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
[AdditionalAssembly(typeof(PaymentAppService))]
[AdditionalAssembly(typeof(InvoiceAppService))]
[AdditionalAssembly(typeof(WalletAppService))]
public class ZarinPalSandboxTestModule : AbpModule
{
    private SqliteConnection _connection = null!;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<TestPermissionChecker>();
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(
            serviceProvider => serviceProvider.GetRequiredService<TestPermissionChecker>()));

        context.Services.AddSingleton<ZarinPalSandboxScript>();
        context.Services.AddSingleton<HarnessTenantDomains>();
        context.Services.Replace(ServiceDescriptor.Singleton<ITenantDomainStore>(
            serviceProvider => serviceProvider.GetRequiredService<HarnessTenantDomains>()));
        context.Services.AddSingleton<HarnessSettings>();
        context.Services.Replace(ServiceDescriptor.Singleton<ISettingProvider, HarnessSettingProvider>());
        context.Services.Replace(ServiceDescriptor.Singleton<IAbpDistributedLock, HarnessDistributedLock>());
        context.Services.AddSingleton<IExchangeRateLookup, UnusedExchangeRateLookup>();
        context.Services.AddTransient<SufiChain.SufiPlatform.SufiFinance.Accounting.IAccountingPostingRuleLookup, NoAccountingPostingRuleLookup>();
        // Payment completion constructs every handler, including the orphaned-invoice handler.
        // This sandbox does not host the inbox or identity store those alerts use.
        context.Services.AddSingleton<RecordingNotificationPublisher>();
        context.Services.AddSingleton<INotificationPublisher>(provider => provider.GetRequiredService<RecordingNotificationPublisher>());
        var users = Substitute.For<IIdentityUserRepository>();
        users.GetListByNormalizedRoleNameAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<IdentityUser>());
        context.Services.AddSingleton(users);

        Configure<AbpStringEncryptionOptions>(options =>
        {
            options.DefaultPassPhrase = "1234567890abcdef";
            options.DefaultSalt = Encoding.UTF8.GetBytes("1234567890abcdef");
            options.InitVectorBytes = Encoding.UTF8.GetBytes("1234567890abcdef");
            options.Keysize = 256;
        });

        Configure<ZarinPalPaymentProviderOptions>(options =>
        {
            options.SandboxApiRequestUrl = "https://sandbox.zarinpal.com/pg/v4/payment/request.json";
            options.SandboxApiVerificationUrl = "https://sandbox.zarinpal.com/pg/v4/payment/verify.json";
            options.SandboxApiRefundUrl = "https://sandbox.zarinpal.com/pg/v4/payment/refund.json";
            options.SandboxPaymentPageUrl = "https://sandbox.zarinpal.com/pg/StartPay/";
            options.SandboxApiUnverifiedUrl = "https://sandbox.zarinpal.com/pg/v4/payment/unVerified.json";
            options.SandboxReportUrl = "https://sandbox.zarinpal.com/api/v4/graphql";
        });

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:EnabledProviders:0"] = ShaparakZarinPalPaymentProvider.ProviderKey,
                ["SufiFinance:Payments:AllowedEnvironments:0"] = nameof(GatewayEnvironment.Sandbox),
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = "https://console.example",
                ["App:SelfUrl"] = "https://console.example"
            })
            .Build();
        context.Services.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));

        context.Services.AddHttpClient(ZarinPalPaymentProviderOptions.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
                new ZarinPalSandboxHandler(serviceProvider.GetRequiredService<ZarinPalSandboxScript>()));

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinancePaymentsDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinanceInvoicingDbProperties.ConnectionStringName] = "Data Source=:memory:";
            options.ConnectionStrings[SufiFinanceWalletsDbProperties.ConnectionStringName] = "Data Source=:memory:";
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configurationContext => configurationContext.DbContextOptions.UseSqlite(_connection)));
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinancePaymentsDbContext>());
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceInvoicingDbContext>());
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceWalletsDbContext>());
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _connection.Dispose();
}
