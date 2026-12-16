using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.AspNetCore.DataProtection;

public sealed class SufiDataProtectionRingStartupLogger : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<SufiDataProtectionRingStartupLogger> _logger;

    public SufiDataProtectionRingStartupLogger(
        IServiceProvider services,
        IHostEnvironment environment,
        ILogger<SufiDataProtectionRingStartupLogger> logger)
    {
        _services = services;
        _environment = environment;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var snapshot = SufiDataProtectionRing.Read(_services, _environment);
        SufiDataProtectionRing.Log(_logger, snapshot);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
