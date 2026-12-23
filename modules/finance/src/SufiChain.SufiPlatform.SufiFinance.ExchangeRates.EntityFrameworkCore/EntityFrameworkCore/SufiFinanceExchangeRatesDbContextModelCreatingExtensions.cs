using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.EntityFrameworkCore;

public static class SufiFinanceExchangeRatesDbContextModelCreatingExtensions
{
    public static void ConfigureSufiFinanceExchangeRates(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<ExchangeProviderConfig>(entity =>
        {
            entity.ToTable(
                SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "ProviderConfigs",
                SufiFinanceExchangeRatesDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(config => config.ProviderKey).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.ProviderKeyLength);
            entity.Property(config => config.DisplayName).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.NameLength);
            entity.Property(config => config.ApiBaseUrl).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.UrlLength);
            entity.Property(config => config.LastError)
                .HasMaxLength(SufiFinanceExchangeRatesConsts.ErrorLength);
            entity.Property(config => config.Settings)
                .HasMaxLength(SufiFinanceExchangeRatesConsts.SettingsLength)
                .HasConversion(
                    value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    value => JsonSerializer.Deserialize<Dictionary<string, string>>(
                        value, (JsonSerializerOptions?)null) ?? new Dictionary<string, string>())
                .Metadata.SetValueComparer(DictionaryComparer);
            entity.Property(config => config.SupportedPairs)
                .HasMaxLength(SufiFinanceExchangeRatesConsts.SettingsLength)
                .HasConversion(
                    value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    value => JsonSerializer.Deserialize<List<string>>(
                        value, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(ListComparer);
            entity.Property(config => config.ConcurrencyStamp).IsConcurrencyToken();

            entity.HasIndex(config => new { config.TenantId, config.ProviderKey })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");
            entity.HasIndex(config => new { config.TenantId, config.IsActive, config.Priority });
            entity.HasIndex(config => new { config.TenantId, config.LastTestSucceeded });
        });

        builder.Entity<ExchangeRate>(entity =>
        {
            entity.ToTable(
                SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "Rates",
                SufiFinanceExchangeRatesDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(rate => rate.FromCurrency).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength);
            entity.Property(rate => rate.ToCurrency).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength);
            entity.Property(rate => rate.ProviderKey).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.ProviderKeyLength);
            entity.Property(rate => rate.Rate).HasPrecision(38, 18);
            entity.Property(rate => rate.Notes).HasMaxLength(SufiFinanceExchangeRatesConsts.NotesLength);
            entity.Property(rate => rate.ConcurrencyStamp).IsConcurrencyToken();

            entity.HasIndex(rate => new
            {
                rate.TenantId,
                rate.FromCurrency,
                rate.ToCurrency,
                rate.ProviderKey
            });
            entity.HasIndex(rate => new
            {
                rate.TenantId,
                rate.FromCurrency,
                rate.ToCurrency,
                rate.IsActive,
                rate.Priority
            });
            entity.HasIndex(rate => new { rate.TenantId, rate.IsActive, rate.ExpiresAt });
            entity.HasIndex(rate => new { rate.TenantId, rate.IsManual });
        });

        builder.Entity<ConversionQuote>(entity =>
        {
            entity.ToTable(
                SufiFinanceExchangeRatesDbProperties.DbTablePrefix + "Quotes",
                SufiFinanceExchangeRatesDbProperties.DbSchema);
            entity.ConfigureByConvention();

            entity.Property(quote => quote.FromCurrency).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength);
            entity.Property(quote => quote.ToCurrency).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.CurrencyCodeLength);
            entity.Property(quote => quote.ProviderKey).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.ProviderKeyLength);
            entity.Property(quote => quote.Path).IsRequired()
                .HasMaxLength(SufiFinanceExchangeRatesConsts.SettingsLength);
            entity.Property(quote => quote.SourceAmount).HasPrecision(38, 18);
            entity.Property(quote => quote.Rate).HasPrecision(38, 18);
            entity.Property(quote => quote.ResultAmount).HasPrecision(38, 18);

            entity.HasIndex(quote => new { quote.TenantId, quote.ExpiresAt });
            entity.HasIndex(quote => new
            {
                quote.TenantId,
                quote.FromCurrency,
                quote.ToCurrency,
                quote.CreatedAt
            });
        });
    }

    private static readonly ValueComparer<Dictionary<string, string>> DictionaryComparer = new(
        (left, right) => DictionaryEquals(left, right),
        value => DictionaryHashCode(value),
        value => CloneDictionary(value));

    private static readonly ValueComparer<List<string>> ListComparer = new(
        (left, right) => ListEquals(left, right),
        value => ListHashCode(value),
        value => CloneList(value));

    private static bool DictionaryEquals(
        Dictionary<string, string>? left,
        Dictionary<string, string>? right)
    {
        return ReferenceEquals(left, right) ||
               left is not null &&
               right is not null &&
               left.Count == right.Count &&
               left.All(pair => right.TryGetValue(pair.Key, out var value) && value == pair.Value);
    }

    private static int DictionaryHashCode(Dictionary<string, string> value)
    {
        return value.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Aggregate(0, (hash, pair) => HashCode.Combine(hash, pair.Key, pair.Value));
    }

    private static Dictionary<string, string> CloneDictionary(Dictionary<string, string> value)
    {
        return new Dictionary<string, string>(value, StringComparer.OrdinalIgnoreCase);
    }

    private static bool ListEquals(List<string>? left, List<string>? right)
    {
        return ReferenceEquals(left, right) ||
               left is not null && right is not null && left.SequenceEqual(right);
    }

    private static int ListHashCode(List<string> value)
    {
        return value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item));
    }

    private static List<string> CloneList(List<string> value)
    {
        return value.ToList();
    }
}
