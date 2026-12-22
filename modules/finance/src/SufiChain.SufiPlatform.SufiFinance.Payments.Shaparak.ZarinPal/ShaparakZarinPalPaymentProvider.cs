using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal;
using SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal.Internal.Models;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.ZarinPal;

public class ShaparakZarinPalPaymentProvider
    : ISufiPaymentProvider, IPaymentServerReverify, IZarinPalRecoveryGateway, IPaymentReportGateway, ITransientDependency
{
    public const string ProviderKey = "Shaparak.ZarinPal";
    public const string MerchantIdParameter = "MerchantId";
    public const string AuthorizationTokenParameter = "AuthorizationToken";
    public const string DescriptionParameter = "Description";
    public const string MobileParameter = "Mobile";
    public const string EmailParameter = "Email";
    public const string TerminalIdParameter = "TerminalId";

    private const string SessionQuery = """
        query Sessions($terminal_id: ID, $filter: FilterEnum, $limit: Int, $offset: Int) {
          Session(terminal_id: $terminal_id, filter: $filter, limit: $limit, offset: $offset) {
            id
            status
            amount
            authority
            reference_id
            created_at
          }
        }
        """;

    protected IHttpClientFactory HttpClientFactory { get; }
    protected ZarinPalPaymentProviderOptions Options { get; }
    protected ILogger<ShaparakZarinPalPaymentProvider> Logger { get; }

    public virtual string Key => ProviderKey;

    public ShaparakZarinPalPaymentProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<ZarinPalPaymentProviderOptions> options,
        ILogger<ShaparakZarinPalPaymentProvider> logger)
    {
        HttpClientFactory = httpClientFactory;
        Options = options.Value;
        Logger = logger;
    }

    public virtual async Task<PaymentRequestResult> RequestAsync(
        PaymentProviderContext context,
        CancellationToken cancellationToken = default)
    {
        var merchantId = GetRequiredParameter(context.Parameters, MerchantIdParameter);
        var amountInRials = ZarinPalProtocol.ConvertAmountToRials(context.Amount, context.CurrencyCode);
        var model = new ZarinPalRequestModel
        {
            MerchantId = merchantId,
            CallbackUrl = context.CallbackUrl,
            Description = GetOptionalParameter(context.Parameters, DescriptionParameter)
                ?? $"Payment {context.TrackingNumber}",
            Amount = amountInRials,
            Mobile = GetOptionalParameter(context.Parameters, MobileParameter),
            Email = GetOptionalParameter(context.Parameters, EmailParameter)
        };

        var response = await PostAsync(
            "request",
            GetRequestUrl(context.Environment),
            model,
            cancellationToken,
            retryTransientFailure: true);

        if (response.Code != ZarinPalProtocol.SucceededCode ||
            string.IsNullOrWhiteSpace(response.Authority))
        {
            return new PaymentRequestResult(
                false,
                null,
                null,
                response.Code.ToString(),
                ZarinPalProtocol.GetMessageKey(response.Code));
        }

        return new PaymentRequestResult(
            true,
            response.Authority,
            GatewayTransport.Redirect(GetPaymentPageUrl(context.Environment) + response.Authority),
            response.Code.ToString(),
            ZarinPalProtocol.GetMessageKey(response.Code));
    }

    public virtual async Task<PaymentVerifyResult> VerifyAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        context.CallbackValues.TryGetValue("Status", out var callbackStatus);
        context.CallbackValues.TryGetValue("Authority", out var callbackAuthority);

        if (!string.Equals(callbackStatus, "OK", StringComparison.OrdinalIgnoreCase))
        {
            return new PaymentVerifyResult(
                false,
                null,
                null,
                callbackStatus,
                "Payments:Provider:ZarinPal:CallbackRejected");
        }

        if (string.IsNullOrWhiteSpace(context.GatewayReference) ||
            !string.Equals(callbackAuthority, context.GatewayReference, StringComparison.Ordinal))
        {
            return new PaymentVerifyResult(
                false,
                null,
                null,
                "AUTHORITY_MISMATCH",
                "Payments:Provider:ZarinPal:AuthorityMismatch");
        }

        return await VerifyAuthorityAsync(context, context.GatewayReference, cancellationToken);
    }

    public virtual Task<PaymentVerifyResult> VerifyWithoutCallbackAsync(
        PaymentCallbackContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(context.GatewayReference))
        {
            return Task.FromResult(new PaymentVerifyResult(
                false,
                null,
                null,
                "AUTHORITY_MISSING",
                "Payments:Provider:ZarinPal:AuthorityMismatch"));
        }

        return VerifyAuthorityAsync(context, context.GatewayReference, cancellationToken);
    }

    public virtual long ToRials(decimal amount, string currencyCode)
        => ZarinPalProtocol.ConvertAmountToRials(amount, currencyCode);

    public virtual async Task<ZarinPalUnverifiedInquiry> ListUnverifiedAsync(
        GatewayEnvironment environment,
        IReadOnlyDictionary<string, string> parameters,
        CancellationToken cancellationToken = default)
    {
        var response = await PostAsync(
            "unverified",
            GetUnverifiedUrl(environment),
            new ZarinPalMerchantModel
            {
                MerchantId = GetRequiredParameter(parameters, MerchantIdParameter)
            },
            cancellationToken,
            retryTransientFailure: true);
        return string.IsNullOrWhiteSpace(response.Body)
            ? new ZarinPalUnverifiedInquiry(false, response.Code, [])
            : ZarinPalRecoveryReader.ReadUnverified(response.Body, response.Code);
    }

    public virtual async Task<PaymentReportPull> ListTransactionsAsync(
        GatewayEnvironment environment,
        IReadOnlyDictionary<string, string> parameters,
        DateTimeOffset fromInclusive,
        DateTimeOffset toExclusive,
        int pageSize,
        int maxPages,
        CancellationToken cancellationToken = default)
    {
        var terminalId = GetOptionalParameter(parameters, TerminalIdParameter);
        var token = GetOptionalParameter(parameters, AuthorizationTokenParameter);
        if (string.IsNullOrWhiteSpace(terminalId) || string.IsNullOrWhiteSpace(token))
        {
            return new PaymentReportPull(false, "ZarinPalReportCredentialsMissing", []);
        }

        var collected = new List<PaymentReportTransaction>();
        for (var page = 0; page < maxPages; page++)
        {
            var pull = await PostReportPageAsync(
                environment,
                token,
                terminalId,
                pageSize,
                page * pageSize,
                cancellationToken);
            if (!pull.Available)
            {
                return page == 0 ? pull : new PaymentReportPull(true, null, collected);
            }

            if (pull.Transactions.Count == 0)
            {
                break;
            }

            var inWindow = pull.Transactions
                .Where(row => !row.CreatedAt.HasValue || (row.CreatedAt.Value >= fromInclusive && row.CreatedAt.Value < toExclusive))
                .ToList();
            collected.AddRange(inWindow);

            var dated = pull.Transactions.Where(row => row.CreatedAt.HasValue).Select(row => row.CreatedAt!.Value).ToList();
            var descending = dated.Count >= 2 && dated[0] > dated[^1];
            if (descending && dated.All(moment => moment < fromInclusive))
            {
                break;
            }

            if (pull.Transactions.Count < pageSize)
            {
                break;
            }
        }

        return new PaymentReportPull(true, null, collected);
    }

    private async Task<PaymentReportPull> PostReportPageAsync(
        GatewayEnvironment environment,
        string authorizationToken,
        string terminalId,
        int pageSize,
        int offset,
        CancellationToken cancellationToken)
    {
        var response = await PostAsync(
            "report",
            GetReportUrl(environment),
            new ZarinPalGraphQlRequest
            {
                Query = SessionQuery,
                Variables = new Dictionary<string, object?>
                {
                    ["terminal_id"] = terminalId,
                    ["filter"] = "ACTIVE",
                    ["limit"] = pageSize,
                    ["offset"] = offset
                }
            },
            cancellationToken,
            retryTransientFailure: true,
            authorizationToken);
        return string.IsNullOrWhiteSpace(response.Body)
            ? new PaymentReportPull(false, "ZarinPalReportUnavailable", [])
            : ZarinPalRecoveryReader.ReadSessions(response.Body, response.Code);
    }

    private async Task<PaymentVerifyResult> VerifyAuthorityAsync(
        PaymentCallbackContext context,
        string authority,
        CancellationToken cancellationToken)
    {
        var amountInRials = ZarinPalProtocol.ConvertAmountToRials(context.Amount, context.CurrencyCode);
        var response = await PostAsync(
            "verify",
            GetVerificationUrl(context.Environment),
            new ZarinPalVerificationModel
            {
                MerchantId = GetRequiredParameter(context.Parameters, MerchantIdParameter),
                Amount = amountInRials,
                Authority = authority
            },
            cancellationToken,
            retryTransientFailure: true);

        var succeeded = response.Code is ZarinPalProtocol.SucceededCode or ZarinPalProtocol.AlreadyVerifiedCode;
        decimal? verifiedAmount = succeeded
            ? ZarinPalProtocol.ConvertRialsToPaymentCurrency(amountInRials, context.CurrencyCode)
            : null;

        return new PaymentVerifyResult(
            succeeded,
            verifiedAmount,
            succeeded ? response.RefId?.ToString() : null,
            response.Code.ToString(),
            ZarinPalProtocol.GetMessageKey(response.Code),
            succeeded ? response.CardHash : null,
            succeeded ? ZarinPalSensitiveData.MaskCardPan(response.CardPan) : null);
    }

    public virtual async Task<PaymentRefundResult> RefundAsync(
        PaymentRefundContext context,
        CancellationToken cancellationToken = default)
    {
        var authorizationToken = GetOptionalParameter(context.Parameters, AuthorizationTokenParameter);
        var response = await PostAsync(
            "refund",
            GetRefundUrl(context.Environment),
            new ZarinPalRefundRequestModel
            {
                MerchantId = GetRequiredParameter(context.Parameters, MerchantIdParameter),
                Authority = context.GatewayReference,
                Amount = ZarinPalProtocol.ConvertAmountToRials(context.Amount, context.CurrencyCode)
            },
            cancellationToken,
            retryTransientFailure: false,
            authorizationToken);

        var succeeded = response.Code == ZarinPalProtocol.SucceededCode;
        var refundReference = response.RefundRefId ?? response.RefId?.ToString();

        return new PaymentRefundResult(
            succeeded,
            succeeded ? context.Amount : null,
            succeeded ? refundReference : null,
            response.Code.ToString(),
            ZarinPalProtocol.GetMessageKey(response.Code));
    }

    private async Task<ZarinPalParsedResponse> PostAsync<TRequest>(
        string operation,
        string url,
        TRequest request,
        CancellationToken cancellationToken,
        bool retryTransientFailure,
        string? authorizationToken = null)
    {
        try
        {
            return await SendAsync(operation, url, request, cancellationToken, authorizationToken);
        }
        catch (Exception exception) when (retryTransientFailure
            && IsTransient(exception)
            && !cancellationToken.IsCancellationRequested)
        {
            Logger.LogWarning(
                "ZarinPal {Operation} failed before a response and will be retried once.",
                operation);
            return await SendAsync(operation, url, request, cancellationToken, authorizationToken);
        }
    }

    private async Task<ZarinPalParsedResponse> SendAsync<TRequest>(
        string operation,
        string url,
        TRequest request,
        CancellationToken cancellationToken,
        string? authorizationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(authorizationToken))
        {
            message.Headers.TryAddWithoutValidation("Authorization", "Bearer " + authorizationToken);
        }

        using var response = await HttpClientFactory
            .CreateClient(ZarinPalPaymentProviderOptions.HttpClientName)
            .SendAsync(message, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(content))
        {
            Logger.LogInformation(
                "ZarinPal {Operation} returned HTTP {StatusCode} without a body.",
                operation,
                (int)response.StatusCode);
            return new ZarinPalParsedResponse { Code = (int)response.StatusCode };
        }

        var parsed = ZarinPalResponseReader.Read(content, (int)response.StatusCode);
        Logger.LogInformation(
            "ZarinPal {Operation} finished with code {Code}.",
            operation,
            parsed.Code);
        return parsed;
    }

    private static bool IsTransient(Exception exception)
    {
        return exception is HttpRequestException or TimeoutException or TaskCanceledException;
    }

    protected virtual string GetRequestUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxApiRequestUrl : Options.ApiRequestUrl;

    protected virtual string GetVerificationUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxApiVerificationUrl : Options.ApiVerificationUrl;

    protected virtual string GetRefundUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxApiRefundUrl : Options.ApiRefundUrl;

    protected virtual string GetPaymentPageUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxPaymentPageUrl : Options.PaymentPageUrl;

    protected virtual string GetUnverifiedUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxApiUnverifiedUrl : Options.ApiUnverifiedUrl;

    protected virtual string GetReportUrl(GatewayEnvironment environment)
        => environment == GatewayEnvironment.Sandbox ? Options.SandboxReportUrl : Options.ReportUrl;

    protected virtual string GetRequiredParameter(IReadOnlyDictionary<string, string> parameters, string name)
    {
        var value = GetOptionalParameter(parameters, name);
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"ZarinPal parameter '{name}' is required.");
    }

    protected virtual string? GetOptionalParameter(IReadOnlyDictionary<string, string> parameters, string name)
    {
        return parameters.TryGetValue(name, out var value) ? value : null;
    }
}
