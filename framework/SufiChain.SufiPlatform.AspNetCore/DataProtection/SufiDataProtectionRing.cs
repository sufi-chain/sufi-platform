using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SufiChain.SufiPlatform.AspNetCore.DataProtection;

public sealed record SufiDataProtectionRingSnapshot(
    string? ApplicationName,
    string? EnvironmentName,
    string? RedisKey,
    string? CertificateThumbprint,
    string? RepositoryType,
    int? KeyCount);

public static class SufiDataProtectionRing
{
    public const string Purpose = "SufiPlatform.Identity.Tokens";

    public static SufiDataProtectionRingSnapshot Read(
        IServiceProvider services,
        IHostEnvironment? environment = null)
    {
        var named = services.GetService<IOptions<SufiDataProtectionRingOptions>>()?.Value
            ?? new SufiDataProtectionRingOptions();
        var keys = services.GetService<IOptions<KeyManagementOptions>>()?.Value;
        var repository = keys?.XmlRepository;
        int? count = null;
        if (repository != null)
        {
            try
            {
                count = repository.GetAllElements().Count();
            }
            catch (Exception)
            {
                count = null;
            }
        }

        return new SufiDataProtectionRingSnapshot(
            named.ApplicationName,
            named.EnvironmentName ?? environment?.EnvironmentName,
            named.RedisKey,
            named.CertificateThumbprint,
            repository?.GetType().Name,
            count);
    }

    public static void Log(ILogger logger, SufiDataProtectionRingSnapshot snapshot)
    {
        logger.LogInformation(
            "Data protection ring ApplicationName={ApplicationName} Environment={Environment} RedisKey={RedisKey} CertificateThumbprint={CertificateThumbprint} Repository={Repository} KeyCount={KeyCount}",
            snapshot.ApplicationName,
            snapshot.EnvironmentName,
            snapshot.RedisKey,
            snapshot.CertificateThumbprint,
            snapshot.RepositoryType,
            snapshot.KeyCount);

        if (snapshot.KeyCount == 0)
        {
            logger.LogWarning(
                "Data protection key ring is empty after start. Password-reset and confirm-email links will not survive a process restart until Redis keeps the keys and the certificate stays stable.");
        }
    }

    public static IDataProtector CreateProtector(IDataProtectionProvider provider) =>
        provider.CreateProtector(Purpose);
}

public sealed class SharedXmlRepository : IXmlRepository
{
    private readonly List<XElement> _elements = new();
    private readonly object _gate = new();

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        lock (_gate)
        {
            return _elements.Select(e => new XElement(e)).ToList();
        }
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        lock (_gate)
        {
            _elements.Add(new XElement(element));
        }
    }
}
