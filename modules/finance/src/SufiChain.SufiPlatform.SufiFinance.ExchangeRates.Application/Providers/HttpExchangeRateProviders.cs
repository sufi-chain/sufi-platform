using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public abstract class HttpExchangeRateProvider : IExchangeRateProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IExchangeProviderSettingProtector _settingProtector;
    public abstract ExchangeProviderKind Kind { get; }

    protected HttpExchangeRateProvider(
        IHttpClientFactory httpClientFactory,
        IExchangeProviderSettingProtector settingProtector)
    {
        _httpClientFactory = httpClientFactory;
        _settingProtector = settingProtector;
    }

    public virtual async Task<bool> TestAsync(ExchangeProviderConfig config, CancellationToken cancellationToken = default) =>
        (await GetRatesAsync(config, cancellationToken)).Count > 0;

    public async Task<IReadOnlyList<ExchangeProviderRate>> GetRatesAsync(
        ExchangeProviderConfig config, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient(GetType().FullName!);
        client.BaseAddress = new Uri(config.ApiBaseUrl.TrimEnd('/') + "/");
        var settings = _settingProtector.Unprotect(config.Settings);
        ApplyHeaders(client, settings);
        return await FetchAsync(client, config, settings, cancellationToken);
    }

    protected virtual void ApplyHeaders(HttpClient client, IReadOnlyDictionary<string, string> settings)
    {
        if (settings.TryGetValue("ApiKey", out var apiKey) && !string.IsNullOrWhiteSpace(apiKey))
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-API-Key", apiKey);
    }

    protected abstract Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(
        HttpClient client, ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings,
        CancellationToken cancellationToken);

    protected static IEnumerable<(string From, string To)> GetPairs(ExchangeProviderConfig config) =>
        config.SupportedPairs.Select(pair => pair.Split('/'))
            .Where(parts => parts.Length == 2).Select(parts => (parts[0], parts[1]));

    protected static decimal ReadDecimal(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => value.GetDecimal(),
        JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var result) => result,
        _ => 0m
    };
}

public class BinanceExchangeRateProvider(
    IHttpClientFactory factory,
    IExchangeProviderSettingProtector settingProtector) : HttpExchangeRateProvider(factory, settingProtector)
{
    public override ExchangeProviderKind Kind => ExchangeProviderKind.Binance;
    protected override async Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(HttpClient client,
        ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings, CancellationToken cancellationToken)
    {
        var result = new List<ExchangeProviderRate>();
        foreach (var (from, to) in GetPairs(config))
        {
            using var json = await client.GetFromJsonAsync<JsonDocument>(
                $"api/v3/ticker/price?symbol={Uri.EscapeDataString(from + to)}", cancellationToken);
            var rate = json?.RootElement.TryGetProperty("price", out var price) == true ? ReadDecimal(price) : 0m;
            if (rate > 0) result.Add(new(from, to, rate, DateTime.UtcNow));
        }
        return result;
    }
}

public class CoinbaseExchangeRateProvider(
    IHttpClientFactory factory,
    IExchangeProviderSettingProtector settingProtector) : HttpExchangeRateProvider(factory, settingProtector)
{
    public override ExchangeProviderKind Kind => ExchangeProviderKind.Coinbase;
    protected override async Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(HttpClient client,
        ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings, CancellationToken cancellationToken)
    {
        var result = new List<ExchangeProviderRate>();
        foreach (var (from, to) in GetPairs(config))
        {
            using var json = await client.GetFromJsonAsync<JsonDocument>(
                $"v2/exchange-rates?currency={Uri.EscapeDataString(from)}", cancellationToken);
            var root = json?.RootElement;
            if (root is null || !root.Value.TryGetProperty("data", out var data) ||
                !data.TryGetProperty("rates", out var rates) || !rates.TryGetProperty(to, out var value)) continue;
            var rate = ReadDecimal(value);
            if (rate > 0) result.Add(new(from, to, rate, DateTime.UtcNow));
        }
        return result;
    }
}

public class CoinGeckoExchangeRateProvider(
    IHttpClientFactory factory,
    IExchangeProviderSettingProtector settingProtector) : HttpExchangeRateProvider(factory, settingProtector)
{
    public override ExchangeProviderKind Kind => ExchangeProviderKind.CoinGecko;
    protected override void ApplyHeaders(HttpClient client, IReadOnlyDictionary<string, string> settings)
    {
        if (settings.TryGetValue("ApiKey", out var apiKey) && !string.IsNullOrWhiteSpace(apiKey))
            client.DefaultRequestHeaders.TryAddWithoutValidation("x-cg-demo-api-key", apiKey);
    }

    protected override async Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(HttpClient client,
        ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings, CancellationToken cancellationToken)
    {
        var result = new List<ExchangeProviderRate>();
        foreach (var (from, to) in GetPairs(config))
        {
            var coinId = settings.TryGetValue($"CoinId:{from}", out var configured)
                ? configured
                : from.ToLowerInvariant();
            using var json = await client.GetFromJsonAsync<JsonDocument>(
                $"api/v3/simple/price?ids={Uri.EscapeDataString(coinId)}&vs_currencies={Uri.EscapeDataString(to.ToLowerInvariant())}",
                cancellationToken);
            var root = json?.RootElement;
            if (root is null || !root.Value.TryGetProperty(coinId, out var coin) ||
                !coin.TryGetProperty(to.ToLowerInvariant(), out var value)) continue;
            var rate = ReadDecimal(value);
            if (rate > 0) result.Add(new(from, to, rate, DateTime.UtcNow));
        }
        return result;
    }
}

public class WallexExchangeRateProvider(
    IHttpClientFactory factory,
    IExchangeProviderSettingProtector settingProtector) : HttpExchangeRateProvider(factory, settingProtector)
{
    public override ExchangeProviderKind Kind => ExchangeProviderKind.Wallex;
    protected override async Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(HttpClient client,
        ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings, CancellationToken cancellationToken)
    {
        using var json = await client.GetFromJsonAsync<JsonDocument>("v1/markets", cancellationToken);
        var result = new List<ExchangeProviderRate>();
        if (json?.RootElement.TryGetProperty("result", out var markets) != true) return result;
        if (markets.TryGetProperty("symbols", out var symbols)) markets = symbols;
        foreach (var (from, to) in GetPairs(config))
        {
            var symbol = from + to;
            if (!markets.TryGetProperty(symbol, out var market)) continue;
            var rate = market.TryGetProperty("stats", out var stats) && stats.TryGetProperty("lastPrice", out var price)
                ? ReadDecimal(price) : market.TryGetProperty("lastPrice", out price) ? ReadDecimal(price) : 0m;
            if (rate > 0) result.Add(new(from, to, rate, DateTime.UtcNow));
        }
        return result;
    }
}

public class NobitexExchangeRateProvider(
    IHttpClientFactory factory,
    IExchangeProviderSettingProtector settingProtector) : HttpExchangeRateProvider(factory, settingProtector)
{
    public override ExchangeProviderKind Kind => ExchangeProviderKind.Nobitex;
    protected override async Task<IReadOnlyList<ExchangeProviderRate>> FetchAsync(HttpClient client,
        ExchangeProviderConfig config, IReadOnlyDictionary<string, string> settings, CancellationToken cancellationToken)
    {
        var result = new List<ExchangeProviderRate>();
        foreach (var (from, to) in GetPairs(config))
        {
            using var response = await client.GetAsync(
                $"market/stats?srcCurrency={Uri.EscapeDataString(from.ToLowerInvariant())}&dstCurrency={Uri.EscapeDataString(to.ToLowerInvariant())}",
                cancellationToken);
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (!json.RootElement.TryGetProperty("stats", out var stats)) continue;
            var key = $"{from.ToLowerInvariant()}-{to.ToLowerInvariant()}";
            if (!stats.TryGetProperty(key, out var market) || !market.TryGetProperty("latest", out var price)) continue;
            var rate = ReadDecimal(price);
            if (rate > 0) result.Add(new(from, to, rate, DateTime.UtcNow));
        }
        return result;
    }
}
