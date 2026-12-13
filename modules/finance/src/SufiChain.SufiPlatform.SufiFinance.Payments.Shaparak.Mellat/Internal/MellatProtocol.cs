using System.Globalization;
using System.Security;
using System.Xml.Linq;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Shaparak.Mellat.Internal;

internal static class MellatProtocol
{
    public const string SuccessCode = "0";

    public static long ToRials(decimal amount, string currencyCode)
    {
        var value = currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" => amount * 10m,
            _ => throw new InvalidOperationException($"Mellat does not support currency '{currencyCode}'.")
        };

        if (value <= 0 || value != decimal.Truncate(value) || value > long.MaxValue)
        {
            throw new InvalidOperationException("Mellat requires a positive whole-number amount in Iranian rials.");
        }

        return decimal.ToInt64(value);
    }

    public static decimal FromRials(long amount, string currencyCode) =>
        currencyCode.Trim().ToUpperInvariant() switch
        {
            "IRR" => amount,
            "IRT" when amount % 10 == 0 => amount / 10m,
            "IRT" => throw new InvalidOperationException("The verified rial amount cannot be represented exactly in tomans."),
            _ => throw new InvalidOperationException($"Mellat does not support currency '{currencyCode}'.")
        };

    public static string CreateRequest(long terminalId, string userName, string password, long trackingNumber,
        long amount, string callbackUrl, DateTime now, string payerId, string? additionalData) =>
        Envelope("bpPayRequest",
            Element("terminalId", terminalId) +
            Element("userName", userName) +
            Element("userPassword", password) +
            Element("orderId", trackingNumber) +
            Element("amount", amount) +
            Element("localDate", now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)) +
            Element("localTime", now.ToString("HHmmss", CultureInfo.InvariantCulture)) +
            Element("additionalData", additionalData ?? string.Empty) +
            Element("callBackUrl", callbackUrl) +
            Element("payerId", payerId));

    public static string CreateTransactionRequest(string operation, long terminalId, string userName,
        string password, long trackingNumber, string saleReferenceId) =>
        Envelope(operation,
            Element("terminalId", terminalId) +
            Element("userName", userName) +
            Element("userPassword", password) +
            Element("orderId", trackingNumber) +
            Element("saleOrderId", trackingNumber) +
            Element("saleReferenceId", saleReferenceId));

    public static string ParseReturn(string xml)
    {
        try
        {
            return XDocument.Parse(xml).Descendants().First(element => element.Name.LocalName == "return").Value;
        }
        catch (Exception exception) when (exception is System.Xml.XmlException or InvalidOperationException)
        {
            return string.Empty;
        }
    }

    public static string MessageKey(string code) => $"Payments:Provider:Mellat:Code:{code}";

    private static string Envelope(string operation, string body) =>
        "<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" " +
        "xmlns:int=\"http://interfaces.core.sw.bps.com/\"><soapenv:Header/><soapenv:Body>" +
        $"<int:{operation}>{body}</int:{operation}></soapenv:Body></soapenv:Envelope>";

    private static string Element(string name, object value) =>
        $"<{name}>{SecurityElement.Escape(Convert.ToString(value, CultureInfo.InvariantCulture))}</{name}>";
}
