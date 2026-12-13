using DnsClient;
using DnsClient.Protocol;
using Microsoft.Extensions.Logging;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

/// <summary>TXT lookup through the operating system's resolvers. The timeout is the caller's configured value.</summary>
public class CmsDnsTxtLookup : ICmsDnsTxtLookup
{
    private readonly ILogger<CmsDnsTxtLookup> _logger;

    public CmsDnsTxtLookup(ILogger<CmsDnsTxtLookup> logger)
    {
        _logger = logger;
    }

    public virtual async Task<IReadOnlyList<string>> QueryTxtAsync(string host, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return Array.Empty<string>();
        }

        try
        {
            var lookup = new LookupClient(new LookupClientOptions
            {
                Timeout = timeout > TimeSpan.Zero ? timeout : System.Threading.Timeout.InfiniteTimeSpan,
                Retries = 0,
                UseCache = false,
                ThrowDnsErrors = false
            });
            var result = await lookup.QueryAsync(host, QueryType.TXT, cancellationToken: cancellationToken);
            return result.Answers.OfType<TxtRecord>()
                .Select(record => string.Concat(record.Text))
                .ToList();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "SufiCMS could not read TXT records for {Host}", host);
            return Array.Empty<string>();
        }
    }
}
