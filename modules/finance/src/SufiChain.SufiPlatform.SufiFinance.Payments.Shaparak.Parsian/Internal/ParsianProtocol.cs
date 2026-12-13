using System.Globalization;
using System.Security;
using System.Xml.Linq;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Parsian.Internal;

internal static class ParsianProtocol
{
    public static long ToRials(decimal amount, string currencyCode)
    {
        var value = currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" => amount * 10m,
            _ => throw new InvalidOperationException($"Parsian does not support currency '{currencyCode}'.")
        };
        if (value <= 0 || value != decimal.Truncate(value) || value > long.MaxValue)
        {
            throw new InvalidOperationException("Parsian requires a positive whole-number amount in Iranian rials.");
        }
        return decimal.ToInt64(value);
    }

    public static decimal FromRials(long amount, string currencyCode) =>
        currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" when amount % 10 == 0 => amount / 10m,
            "IRT" => throw new InvalidOperationException("The verified rial amount cannot be represented exactly in tomans."),
            _ => throw new InvalidOperationException($"Parsian does not support currency '{currencyCode}'.")
        };

    public static string Sale(string account, long amount, long tracking, string callback, string? additionalData,
        string? originator) =>
        Envelope("soapenv", "http://schemas.xmlsoap.org/soap/envelope/", "sal",
            "https://pec.Shaparak.ir/NewIPGServices/Sale/SaleService", "SalePaymentRequest",
            $"<sal:requestData>{E("sal", "LoginAccount", account)}{E("sal", "Amount", amount)}" +
            $"{E("sal", "OrderId", tracking)}{E("sal", "CallBackUrl", callback)}" +
            $"{E("sal", "AdditionalData", additionalData ?? string.Empty)}{E("sal", "Originator", originator ?? string.Empty)}</sal:requestData>");

    public static string Confirm(string account, string token) =>
        Envelope("soapenv", "http://schemas.xmlsoap.org/soap/envelope/", "con",
            "https://pec.Shaparak.ir/NewIPGServices/Confirm/ConfirmService", "ConfirmPayment",
            $"<con:requestData>{E("con", "LoginAccount", account)}{E("con", "Token", token)}</con:requestData>");

    public static string Reverse(string account, string token) =>
        Envelope("soap", "http://www.w3.org/2003/05/soap-envelope", "rev",
            "https://pec.Shaparak.ir/NewIPGServices/Reversal/ReversalService", "ReversalRequest",
            $"<rev:requestData>{E("rev", "LoginAccount", account)}{E("rev", "Token", token)}</rev:requestData>");

    public static string? Value(string xml, string localName)
    {
        try { return XDocument.Parse(xml).Descendants().FirstOrDefault(x => x.Name.LocalName == localName)?.Value; }
        catch (System.Xml.XmlException) { return null; }
    }

    public static string MessageKey(string? code) => $"Payments:Provider:Parsian:Code:{code ?? "UNKNOWN"}";

    private static string Envelope(string soapPrefix, string soapNamespace, string operationPrefix,
        string operationNamespace, string operation, string body) =>
        $"<{soapPrefix}:Envelope xmlns:{soapPrefix}=\"{soapNamespace}\" xmlns:{operationPrefix}=\"{operationNamespace}\">" +
        $"<{soapPrefix}:Header/><{soapPrefix}:Body><{operationPrefix}:{operation}>{body}" +
        $"</{operationPrefix}:{operation}></{soapPrefix}:Body></{soapPrefix}:Envelope>";
    private static string E(string prefix, string name, object value) =>
        $"<{prefix}:{name}>{SecurityElement.Escape(Convert.ToString(value, CultureInfo.InvariantCulture))}</{prefix}:{name}>";
}
