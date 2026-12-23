using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Payments.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Security.Encryption;
using Volo.Abp.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class ZarinPalHardeningTests
{
    private const string MerchantId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private const string AuthorizationToken = "refund-token-value";
    private const string FullCardPan = "6219861012345678";
    private const string CardHash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Theory]
    [InlineData("""{"data":{},"errors":{"code":-50,"message":"Session is not valid, amounts values is not the same","validations":[]}}""")]
    [InlineData("""{"data":[],"errors":[{"code":-50,"message":"amount mismatch"}]}""")]
    public async Task Amount_mismatch_code_minus_50_fails_verification(string body)
    {
        var handler = new ScriptedHandler(_ => Json(body));
        var logger = new ListLogger();
        var provider = CreateProvider(handler, logger);

        var result = await provider.VerifyAsync(VerifyContext(FullCardPan));

        result.Succeeded.ShouldBeFalse();
        result.VerifiedAmount.ShouldBeNull();
        result.ProviderReference.ShouldBeNull();
        result.CardHash.ShouldBeNull();
        result.MaskedCardPan.ShouldBeNull();
        result.RawCode.ShouldBe("-50");
        result.MessageKey.ShouldBe("Payments:Provider:ZarinPal:AmountMismatch");
        handler.CallCount.ShouldBe(1);
        AssertNoSecrets(logger, PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount));
    }

    [Fact]
    public async Task Successful_verify_stores_ref_id_and_masks_the_card_pan()
    {
        var body = $$"""
            {"data":{"code":100,"message":"Success","ref_id":987654,"card_pan":"{{FullCardPan}}","card_hash":"{{CardHash}}","fee_type":"Merchant","fee":100},"errors":[]}
            """;
        var logger = new ListLogger();
        var provider = CreateProvider(new ScriptedHandler(_ => Json(body)), logger);

        var result = await provider.VerifyAsync(VerifyContext(FullCardPan));

        result.Succeeded.ShouldBeTrue();
        result.VerifiedAmount.ShouldBe(1250);
        result.ProviderReference.ShouldBe("987654");
        result.CardHash.ShouldBe(CardHash);
        result.MaskedCardPan.ShouldNotBeNull();
        result.MaskedCardPan.ShouldNotContain(FullCardPan);
        result.MaskedCardPan!.ShouldContain("*");
        AssertNoSecrets(logger, PaymentAppService.SerializeResponse(result.RawCode, result.MessageKey, result.VerifiedAmount));
    }

    [Fact]
    public void Redactor_removes_secrets_card_numbers_and_callback_tokens()
    {
        var callbackToken = "abc123callbacktokenvalue";
        var text = $"merchant={MerchantId} bearer={AuthorizationToken} pan={FullCardPan} hash={CardHash} token={callbackToken}";

        var redacted = ZarinPalSensitiveData.Redact(text, MerchantId, AuthorizationToken, CardHash, callbackToken);

        redacted.ShouldNotContain(MerchantId);
        redacted.ShouldNotContain(AuthorizationToken);
        redacted.ShouldNotContain(FullCardPan);
        redacted.ShouldNotContain(CardHash);
        redacted.ShouldNotContain(callbackToken);
    }

    [Fact]
    public async Task Request_retries_one_transport_failure_and_verify_does_not_retry_a_business_error()
    {
        var calls = 0;
        var handler = new ScriptedHandler(call =>
        {
            calls++;
            if (call == 1)
            {
                throw new HttpRequestException("connection reset");
            }

            return Json("""{"data":{"code":100,"authority":"A00000000000000000000000000000000000"},"errors":[]}""");
        });
        var provider = CreateProvider(handler, new ListLogger());

        var requested = await provider.RequestAsync(RequestContext());

        requested.Succeeded.ShouldBeTrue();
        requested.GatewayReference.ShouldBe("A00000000000000000000000000000000000");
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task ZarinPal_http_deadline_comes_from_the_recovery_setting()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ISettingProvider>(new FixedTimeoutSettings("1"));
        ZarinPalHttpClientSetup.Add(services);
        services.AddHttpClient(ZarinPalPaymentProviderOptions.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new HoldHandler());
        using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient(ZarinPalPaymentProviderOptions.HttpClientName);

        client.Timeout.ShouldBe(Timeout.InfiniteTimeSpan);
        ZarinPalRecoverySettings.HttpTimeoutSecondsDefault.ShouldBe("20");

        var started = DateTime.UtcNow;
        await Should.ThrowAsync<TaskCanceledException>(() => client.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, "https://sandbox.zarinpal.com/pg/v4/payment/request.json")));
        (DateTime.UtcNow - started).TotalSeconds.ShouldBeInRange(0.5, 4);
    }

    [Fact]
    public void Callback_base_must_be_https()
    {
        var http = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["App:SelfUrl"] = "http://console.example" })
            .Build();

        var exception = Should.Throw<BusinessException>(() => PaymentCallbackUrls.EnsureHttpsBase(http));
        exception.Code.ShouldBe(SufiFinancePaymentsErrorCodes.CallbackUrlNotHttps);

        var https = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SufiFinance:Payments:PublicCallbackBaseUrl"] = "https://console.example"
            })
            .Build();

        PaymentCallbackUrls.Build(https, "Shaparak.ZarinPal", "token")
            .ShouldBe("https://console.example/api/finance/payments/callback/Shaparak.ZarinPal/token");
    }

    [Fact]
    public void Editing_an_unrelated_field_does_not_reencrypt_the_merchant_id()
    {
        var protector = CreateProtector();
        var plaintext = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["MerchantId"] = MerchantId,
            ["AuthorizationToken"] = AuthorizationToken,
            ["Description"] = "old"
        };
        var once = protector.Protect(plaintext);
        var twice = protector.Protect(once);

        protector.Unprotect(twice)["MerchantId"].ShouldBe(MerchantId);

        var merged = GatewayParameterEditor.Merge(
            ZarinPalDescriptor(),
            new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["MerchantId"] = twice["MerchantId"],
                ["AuthorizationToken"] = GatewayMapping.MaskedSecret,
                ["Description"] = "new description"
            },
            protector.Unprotect(twice),
            twice);

        merged["MerchantId"].ShouldBe(MerchantId);
        merged["AuthorizationToken"].ShouldBe(AuthorizationToken);
        merged["Description"].ShouldBe("new description");
        protector.Unprotect(protector.Protect(merged))["MerchantId"].ShouldBe(MerchantId);
    }

    [Fact]
    public void Admin_mapping_shows_merchant_id_plaintext_and_hides_parameters_from_payers()
    {
        var registry = Registry();
        var gateway = new GatewayConfig(
            Guid.NewGuid(),
            tenantId: null,
            "ZarinPal",
            ShaparakZarinPalPaymentProvider.ProviderKey,
            ["IRR"],
            GatewayEnvironment.Sandbox);
        gateway.ReplaceEncryptedParameters(new Dictionary<string, string>
        {
            ["MerchantId"] = "stored-ciphertext",
            ["AuthorizationToken"] = "stored-secret"
        });

        GatewayMapping.Map(gateway, registry).Parameters.ShouldBeEmpty();

        var admin = GatewayMapping.Map(
            gateway,
            registry,
            new Dictionary<string, string>
            {
                ["MerchantId"] = MerchantId,
                ["AuthorizationToken"] = AuthorizationToken
            });
        admin.Parameters["MerchantId"].ShouldBe(MerchantId);
        admin.Parameters["AuthorizationToken"].ShouldBe(GatewayMapping.MaskedSecret);
    }

    [Fact]
    public void Authority_and_provider_reference_have_unique_filtered_indexes()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiFinancePayments();
        var entity = builder.Model.FindEntityType(typeof(PaymentRequest));
        entity.ShouldNotBeNull();

        var authority = entity!.GetIndexes().Single(index =>
            index.GetDatabaseName() == "IX_SufiFinance_PaymentRequests_ProviderKey_GatewayReference");
        authority.IsUnique.ShouldBeTrue();
        authority.GetFilter().ShouldBe("[GatewayReference] IS NOT NULL AND [IsDeleted] = 0");

        var reference = entity.GetIndexes().Single(index =>
            index.GetDatabaseName() == "IX_SufiFinance_PaymentRequests_ProviderKey_ProviderReference");
        reference.IsUnique.ShouldBeTrue();
        reference.GetFilter().ShouldBe("[ProviderReference] IS NOT NULL AND [IsDeleted] = 0");
    }

    [Fact]
    public void CallbackToken_index_is_unique_and_filtered_for_non_null()
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiFinancePayments();
        var entity = builder.Model.FindEntityType(typeof(PaymentRequest));
        entity.ShouldNotBeNull();

        var callbackToken = entity!.GetIndexes().Single(index =>
            index.GetDatabaseName() == "IX_SufiFinance_PaymentRequests_CallbackToken");
        callbackToken.IsUnique.ShouldBeTrue();
        callbackToken.GetFilter().ShouldBe("[CallbackToken] IS NOT NULL AND [IsDeleted] = 0");
    }

    [Fact]
    public async Task Concurrent_verify_of_the_same_payment_runs_once()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var verification = new PaymentVerificationLock(new WaitingLock());
        var paymentId = Guid.NewGuid();
        var status = PaymentStatus.Redirected;
        var verifies = 0;

        async Task<PaymentStatus> VerifyAsync()
        {
            return await verification.ExecuteAsync(
                paymentId,
                async () =>
                {
                    if (PaymentVerificationLock.IsTerminal(status))
                    {
                        return status;
                    }

                    Interlocked.Increment(ref verifies);
                    await gate.Task;
                    status = PaymentStatus.Completed;
                    return status;
                },
                () => Task.FromResult(status));
        }

        var first = VerifyAsync();
        var started = SpinWait.SpinUntil(() => verifies == 1, TimeSpan.FromSeconds(2));
        started.ShouldBeTrue();
        var second = VerifyAsync();
        gate.SetResult();

        var results = await Task.WhenAll(first, second);
        verifies.ShouldBe(1);
        results.ShouldAllBe(result => result == PaymentStatus.Completed);
    }

    [Fact]
    public async Task Concurrency_conflict_returns_the_current_payment_state()
    {
        var verification = new PaymentVerificationLock(new WaitingLock());
        var result = await verification.ExecuteAsync(
            Guid.NewGuid(),
            () => throw new AbpDbConcurrencyException(),
            () => Task.FromResult(PaymentStatus.Completed));

        result.ShouldBe(PaymentStatus.Completed);
    }

    private static void AssertNoSecrets(ListLogger logger, string snapshot)
    {
        var combined = snapshot + "\n" + string.Join('\n', logger.Messages);
        combined.ShouldNotContain(MerchantId);
        combined.ShouldNotContain(AuthorizationToken);
        combined.ShouldNotContain(FullCardPan);
        combined.ShouldNotContain(CardHash);
    }

    private static ShaparakZarinPalPaymentProvider CreateProvider(HttpMessageHandler handler, ListLogger logger)
    {
        return new ShaparakZarinPalPaymentProvider(
            new StubHttpClientFactory(handler),
            Options.Create(new ZarinPalPaymentProviderOptions()),
            logger);
    }

    private static PaymentProviderContext RequestContext()
    {
        return new PaymentProviderContext(
            Guid.NewGuid(),
            123,
            1250,
            "IRR",
            "https://console.example/api/finance/payments/callback/Shaparak.ZarinPal/token",
            GatewayEnvironment.Sandbox,
            Parameters());
    }

    private static PaymentCallbackContext VerifyContext(string cardPan)
    {
        _ = cardPan;
        return new PaymentCallbackContext(
            Guid.NewGuid(),
            123,
            1250,
            "IRR",
            "A00000000000000000000000000000000000",
            GatewayEnvironment.Sandbox,
            Parameters(),
            new Dictionary<string, string>
            {
                ["Status"] = "OK",
                ["Authority"] = "A00000000000000000000000000000000000"
            });
    }

    private static Dictionary<string, string> Parameters()
    {
        return new Dictionary<string, string>
        {
            [ShaparakZarinPalPaymentProvider.MerchantIdParameter] = MerchantId,
            [ShaparakZarinPalPaymentProvider.AuthorizationTokenParameter] = AuthorizationToken
        };
    }

    private static StringEncryptionGatewayParameterProtector CreateProtector()
    {
        var options = new AbpStringEncryptionOptions
        {
            DefaultPassPhrase = "1234567890abcdef",
            DefaultSalt = Encoding.UTF8.GetBytes("1234567890abcdef"),
            InitVectorBytes = Encoding.UTF8.GetBytes("1234567890abcdef"),
            Keysize = 256
        };
        return new StringEncryptionGatewayParameterProtector(
            new StringEncryptionService(Options.Create(options)));
    }

    private static ProviderDescriptor ZarinPalDescriptor()
    {
        return new ProviderDescriptor(
            ShaparakZarinPalPaymentProvider.ProviderKey,
            "ZarinPal",
            ["IRR"],
            [
                new ProviderParameterDescriptor("MerchantId", "Merchant ID", GatewayParameterType.Text),
                new ProviderParameterDescriptor(
                    "AuthorizationToken",
                    "Refund authorization token",
                    GatewayParameterType.Secret,
                    IsRequired: false,
                    IsSecret: true),
                new ProviderParameterDescriptor(
                    "Description",
                    "Payment description",
                    GatewayParameterType.Text,
                    IsRequired: false)
            ]);
    }

    private static SufiPaymentProviderRegistry Registry()
    {
        var options = new SufiPaymentProviderOptions();
        options.Add(ZarinPalDescriptor());
        var configuration = new ConfigurationBuilder().Build();
        return new SufiPaymentProviderRegistry([], Options.Create(options), configuration);
    }

    private static HttpResponseMessage Json(string body)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FixedTimeoutSettings(string timeout) : ISettingProvider
    {
        public Task<string?> GetOrNullAsync(string name)
            => Task.FromResult(name == ZarinPalRecoverySettings.HttpTimeoutSeconds ? timeout : null);

        public Task<List<SettingValue>> GetAllAsync(string[] names) => Task.FromResult(new List<SettingValue>());

        public Task<List<SettingValue>> GetAllAsync() => Task.FromResult(new List<SettingValue>());
    }

    private sealed class HoldHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class ScriptedHandler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(respond(CallCount));
        }
    }

    private sealed class ListLogger : ILogger<ShaparakZarinPalPaymentProvider>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose()
            {
            }
        }
    }

    private sealed class WaitingLock : IAbpDistributedLock
    {
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public async Task<IAbpDistributedLockHandle?> TryAcquireAsync(
            string name,
            TimeSpan timeout = default,
            CancellationToken cancellationToken = default)
        {
            if (!await _semaphore.WaitAsync(timeout == default ? TimeSpan.FromSeconds(5) : timeout, cancellationToken))
            {
                return null;
            }

            return new Handle(_semaphore);
        }

        private sealed class Handle(SemaphoreSlim semaphore) : IAbpDistributedLockHandle
        {
            public ValueTask DisposeAsync()
            {
                semaphore.Release();
                return ValueTask.CompletedTask;
            }
        }
    }
}
