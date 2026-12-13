using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Channels.Email.Settings;
using SufiChain.SufiPlatform.Tenants;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email;

// sufi-chain#458: InboundEmailWorker used to poll tenants only, so the host mailbox was never
// read. It must poll the host first, then every tenant, each in its own service scope.
public class InboundEmailWorkerTests
{
    [Fact]
    public async Task Worker_polls_the_host_mailbox_first_then_every_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var recorder = new RecordingProcessor();
        var settings = new FixedSettingsReader(InboundSettings());
        var scopes = new RecordingScopeFactory(recorder, settings);
        var services = new WorkerServiceProvider(scopes, await CreateTenantsAsync(tenantA, tenantB));
        var worker = new ProbeWorker(scopes);

        await worker.RunAsync(services);

        recorder.ProcessedTenants.ToArray().ShouldBe(new Guid?[] { null, tenantA, tenantB });
        scopes.CreatedScopes.ShouldBe(3);
        settings.Reads.ShouldBe(3);
    }

    [Fact]
    public async Task Worker_skips_the_processor_when_inbound_is_not_configured()
    {
        var tenantA = Guid.NewGuid();
        var recorder = new RecordingProcessor();
        var settings = new FixedSettingsReader(new EmailChannelConnectorRuntimeSettings());
        var scopes = new RecordingScopeFactory(recorder, settings);
        var services = new WorkerServiceProvider(scopes, await CreateTenantsAsync(tenantA));
        var worker = new ProbeWorker(scopes);

        await worker.RunAsync(services);

        recorder.ProcessedTenants.ShouldBeEmpty();
        scopes.CreatedScopes.ShouldBe(2);
    }

    private static EmailChannelConnectorRuntimeSettings InboundSettings() => new()
    {
        Enabled = true,
        InboundEnabled = true,
        InboundProtocol = InboundEmailProtocol.Imap,
        InboundHost = "mail.example.com",
        InboundPort = 993,
        InboundUseSsl = true,
        InboundUserName = "inbox@example.com",
        InboundPassword = "secret"
    };

    private static async Task<List<Tenant>> CreateTenantsAsync(params Guid[] tenantIds)
    {
        var manager = new TenantManager(
            Substitute.For<ITenantValidator>(),
            Substitute.For<ITenantNormalizer>(),
            Substitute.For<ILocalEventBus>(),
            Substitute.For<ITenantRepository>());

        var tenants = new List<Tenant>();
        foreach (var tenantId in tenantIds)
        {
            tenants.Add(await manager.CreateAsync(tenantId, "tenant-" + tenantId.ToString("N")));
        }

        return tenants;
    }

    private sealed class ProbeWorker : InboundEmailWorker
    {
        public ProbeWorker(IServiceScopeFactory scopeFactory)
            : base(new AbpAsyncTimer(), scopeFactory, Substitute.For<IHostApplicationLifetime>())
        {
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetService<ILogger>(Arg.Any<Func<IServiceProvider, object>>()).Returns(NullLogger.Instance);
            LazyServiceProvider = lazy;
        }

        public Task RunAsync(IServiceProvider services)
        {
            return DoWorkAsync(new PeriodicBackgroundWorkerContext(services));
        }
    }

    private sealed class RecordingProcessor : InboundEmailProcessor
    {
        public List<Guid?> ProcessedTenants { get; } = new();

        public RecordingProcessor()
            : base(null!, null!, null!)
        {
        }

        public override Task ProcessAsync(
            EmailChannelConnectorRuntimeSettings settings,
            Guid? tenantId,
            CancellationToken cancellationToken = default)
        {
            ProcessedTenants.Add(tenantId);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedSettingsReader : IEmailChannelConnectorSettingsReader
    {
        private readonly EmailChannelConnectorRuntimeSettings _settings;

        public FixedSettingsReader(EmailChannelConnectorRuntimeSettings settings) => _settings = settings;

        public int Reads { get; private set; }

        public Task<EmailChannelConnectorRuntimeSettings> GetAsync(CancellationToken cancellationToken = default)
        {
            Reads++;
            return Task.FromResult(_settings);
        }
    }

    private sealed class RecordingScopeFactory : IServiceScopeFactory
    {
        private readonly RecordingProcessor _processor;
        private readonly IEmailChannelConnectorSettingsReader _settingsReader;

        public RecordingScopeFactory(RecordingProcessor processor, IEmailChannelConnectorSettingsReader settingsReader)
        {
            _processor = processor;
            _settingsReader = settingsReader;
        }

        public int CreatedScopes { get; private set; }

        public IServiceScope CreateScope()
        {
            CreatedScopes++;
            return new Scope(new ScopeServiceProvider(_processor, _settingsReader, new StackTenant()));
        }

        private sealed class Scope : IServiceScope
        {
            public Scope(IServiceProvider serviceProvider) => ServiceProvider = serviceProvider;

            public IServiceProvider ServiceProvider { get; }

            public void Dispose()
            {
            }
        }
    }

    private sealed class ScopeServiceProvider : IServiceProvider
    {
        private readonly RecordingProcessor _processor;
        private readonly IEmailChannelConnectorSettingsReader _settingsReader;
        private readonly ICurrentTenant _currentTenant;

        public ScopeServiceProvider(
            RecordingProcessor processor,
            IEmailChannelConnectorSettingsReader settingsReader,
            ICurrentTenant currentTenant)
        {
            _processor = processor;
            _settingsReader = settingsReader;
            _currentTenant = currentTenant;
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(ICurrentTenant))
            {
                return _currentTenant;
            }

            if (serviceType == typeof(IEmailChannelConnectorSettingsReader))
            {
                return _settingsReader;
            }

            if (serviceType == typeof(InboundEmailProcessor))
            {
                return _processor;
            }

            return null;
        }
    }

    private sealed class WorkerServiceProvider : IServiceProvider
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ITenantRepository _tenantRepository;

        public WorkerServiceProvider(IServiceScopeFactory scopeFactory, List<Tenant> tenants)
        {
            _scopeFactory = scopeFactory;
            _tenantRepository = Substitute.For<ITenantRepository>();
            _tenantRepository
                .GetListAsync(
                    Arg.Any<string>(),
                    Arg.Any<int>(),
                    Arg.Any<int>(),
                    Arg.Any<string>(),
                    Arg.Any<bool>(),
                    Arg.Any<CancellationToken>())
                .Returns(tenants);
        }

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(ITenantRepository))
            {
                return _tenantRepository;
            }

            if (serviceType == typeof(IServiceScopeFactory))
            {
                return _scopeFactory;
            }

            return null;
        }
    }

    private sealed class StackTenant : ICurrentTenant
    {
        private readonly Stack<(Guid? Id, string? Name)> _stack = new();

        public bool IsAvailable => Id.HasValue;

        public Guid? Id => _stack.Count == 0 ? null : _stack.Peek().Id;

        public string? Name => _stack.Count == 0 ? null : _stack.Peek().Name;

        public IDisposable Change(Guid? id, string? name = null)
        {
            _stack.Push((id, name));
            return new Popper(_stack);
        }

        private sealed class Popper : IDisposable
        {
            private readonly Stack<(Guid? Id, string? Name)> _stack;
            private bool _disposed;

            public Popper(Stack<(Guid? Id, string? Name)> stack) => _stack = stack;

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_stack.Count > 0)
                {
                    _stack.Pop();
                }
            }
        }
    }
}
