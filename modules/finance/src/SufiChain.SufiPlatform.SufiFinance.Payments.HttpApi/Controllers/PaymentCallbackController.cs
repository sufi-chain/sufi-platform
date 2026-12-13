using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Controllers;

[AllowAnonymous]
[Route("api/finance/payments/callback/{providerKey}/{callbackToken}")]
public class PaymentCallbackController : SufiControllerBase
{
    private readonly IPaymentCallbackAppService _appService;

    public PaymentCallbackController(IPaymentCallbackAppService appService)
    {
        _appService = appService;
    }

    [HttpGet]
    public virtual Task<IActionResult> GetAsync(string providerKey, string callbackToken)
    {
        return ProcessAsync(providerKey, callbackToken);
    }

    [HttpPost]
    [RequestSizeLimit(1_048_576)]
    [Consumes("application/x-www-form-urlencoded", "multipart/form-data", "application/json")]
    public virtual Task<IActionResult> PostAsync(string providerKey, string callbackToken)
    {
        return ProcessAsync(providerKey, callbackToken);
    }

    private async Task<IActionResult> ProcessAsync(string providerKey, string callbackToken)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Request.Query)
        {
            values[item.Key] = item.Value.ToString();
        }

        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            foreach (var item in form)
            {
                values[item.Key] = item.Value.ToString();
            }
        }

        var payment = await _appService.ProcessAsync(providerKey, new PaymentCallbackDto
        {
            CallbackToken = callbackToken,
            RequestHost = Request.Host.Host,
            Values = values
        });

        return Redirect(PaymentReturnUrls.Build(
            payment.PublicOrigin,
            payment.Status,
            payment.TrackingNumber,
            payment.PayerRedirectUri));
    }
}

[AllowAnonymous]
[Route("api/finance/payments/webhook/{providerKey}")]
public class PaymentWebhookController : SufiControllerBase
{
    private readonly IPaymentCallbackAppService _appService;

    public PaymentWebhookController(IPaymentCallbackAppService appService)
    {
        _appService = appService;
    }

    [HttpPost]
    [RequestSizeLimit(1_048_576)]
    public virtual async Task<IActionResult> PostAsync(string providerKey)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(HttpContext.RequestAborted);
        var headers = Request.Headers.ToDictionary(
            header => header.Key,
            header => header.Value.ToString(),
            StringComparer.OrdinalIgnoreCase);
        await _appService.ProcessWebhookAsync(providerKey, new PaymentWebhookDto
        {
            Body = body,
            Headers = headers
        });
        return Ok();
    }
}
