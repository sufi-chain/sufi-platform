using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;
using SufiChain.SufiPlatform.AspNetCore.DataProtection;
using Xunit;

namespace SufiChain.SufiPlatform.AspNetCore.Tests;

public class DataProtectionRingTests
{
    [Fact]
    public void Shared_ring_unprotects_a_payload_from_a_second_provider()
    {
        var repository = new SharedXmlRepository();
        var first = CreateProvider(repository);
        var payload = SufiDataProtectionRing.CreateProtector(first).Protect("reset-token");

        var second = CreateProvider(repository);
        SufiDataProtectionRing.CreateProtector(second).Unprotect(payload).ShouldBe("reset-token");
    }

    [Fact]
    public void Empty_ring_logs_a_restart_warning()
    {
        var logger = new CaptureLogger();
        SufiDataProtectionRing.Log(
            logger,
            new SufiDataProtectionRingSnapshot("App", "Staging", "App:Staging:DataProtection-Keys", "ABC", "SharedXmlRepository", 0));

        logger.Messages.ShouldContain(m => m.Contains("key ring is empty", StringComparison.OrdinalIgnoreCase));
        logger.Messages.ShouldContain(m => m.Contains("ApplicationName=App", StringComparison.Ordinal));
    }

    private static IDataProtectionProvider CreateProvider(SharedXmlRepository repository)
    {
        var services = new ServiceCollection();
        services.AddDataProtection()
            .SetApplicationName("SufiPlatform-Test")
            .AddKeyManagementOptions(options => options.XmlRepository = repository);
        return services.BuildServiceProvider().GetRequiredService<IDataProtectionProvider>();
    }

    private sealed class CaptureLogger : ILogger
    {
        public List<string> Messages { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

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
}
