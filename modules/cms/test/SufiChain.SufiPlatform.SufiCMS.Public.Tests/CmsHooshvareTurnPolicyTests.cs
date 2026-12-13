using System;
using System.IO;
using System.Reflection;
using System.Text;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Tests;

public class CmsHooshvareTurnPolicyTests
{
    private static readonly Guid RouteId = Guid.Parse("5d1f3c55-8a0e-4f43-9a51-2f0d8b7c1e11");

    [Fact]
    public void Model_Id_Is_Not_Sent_When_User_Model_Selection_Is_Disallowed()
    {
        // #340: the selector publishes the default route id even when selection is off; the server rejects it.
        CmsHooshvareTurnPolicy.ModelConfigurationIdToSend(false, RouteId).ShouldBeNull();
        CmsHooshvareTurnPolicy.ModelConfigurationIdToSend(false, null).ShouldBeNull();
    }

    [Fact]
    public void Model_Id_Is_Forwarded_When_User_Model_Selection_Is_Allowed()
    {
        CmsHooshvareTurnPolicy.ModelConfigurationIdToSend(true, RouteId).ShouldBe(RouteId);
        CmsHooshvareTurnPolicy.ModelConfigurationIdToSend(true, null).ShouldBeNull();
    }

    [Fact]
    public void Business_Error_Code_And_Data_Are_Described()
    {
        var ex = new BusinessException("SufiAI:ModelRouteNotAllowedForHooshvare")
            .WithData("HooshvareKey", "SufiCMS:Writer")
            .WithData("ModelConfigurationId", RouteId);

        CmsHooshvareTurnPolicy.TryDescribeBusinessError(ex, out var code, out var data).ShouldBeTrue();
        code.ShouldBe("SufiAI:ModelRouteNotAllowedForHooshvare");
        data.ShouldBe($"HooshvareKey=SufiCMS:Writer, ModelConfigurationId={RouteId}");
    }

    [Fact]
    public void Wrapped_Business_Error_Is_Found()
    {
        var ex = new InvalidOperationException("wrapper", new BusinessException("SufiAI:Inner"));

        CmsHooshvareTurnPolicy.TryDescribeBusinessError(ex, out var code, out var data).ShouldBeTrue();
        code.ShouldBe("SufiAI:Inner");
        data.ShouldBeEmpty();
    }

    [Fact]
    public void Non_Business_Error_Is_Not_Described()
    {
        CmsHooshvareTurnPolicy.TryDescribeBusinessError(new TimeoutException(), out var code, out var data).ShouldBeFalse();
        code.ShouldBeNull();
        data.ShouldBeEmpty();
        CmsHooshvareTurnPolicy.TryDescribeBusinessError(null, out _, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(CmsHooshvareTurnPolicy.ProviderAuthorizationFailed, "AI provider authorization failed: check the workspace API key.")]
    [InlineData(CmsHooshvareTurnPolicy.ProviderRateLimited, "The AI provider is limiting requests. Wait a moment and try again.")]
    [InlineData(CmsHooshvareTurnPolicy.ProviderUnavailable, "The AI provider is unavailable right now. Try again in a moment.")]
    public void Provider_status_replaces_the_generic_reply(string code, string text)
    {
        var ex = new BusinessException(code).WithData("StatusCode", 401);
        CmsHooshvareTurnPolicy.ProviderFailureCode(ex).ShouldBe(code);
        CmsHooshvareTurnPolicy.TurnFailureText(ex, key => key == code ? text : "generic", "CmsHooshvare:ReplyFailed")
            .ShouldBe(text);
    }

    [Fact]
    public void A_router_error_fills_the_status_instead_of_leaving_the_placeholder()
    {
        const string template = "The AI provider could not complete the request (HTTP {StatusCode}). Please try again in a moment.";
        var ex = new BusinessException(CmsHooshvareTurnPolicy.ProviderRequestFailed).WithData("StatusCode", 502);

        var text = CmsHooshvareTurnPolicy.TurnFailureText(
            ex,
            key => key == CmsHooshvareTurnPolicy.ProviderRequestFailed ? template : key,
            "CmsHooshvare:ReplyFailed");

        text.ShouldBe("The AI provider could not complete the request (HTTP 502). Please try again in a moment.");
        text.ShouldNotContain("{StatusCode}");
    }

    [Fact]
    public void A_readable_router_error_is_shown_when_the_status_is_already_filled()
    {
        const string readable = "The AI provider could not complete the request. Please try again in a moment.";
        var ex = new BusinessException(CmsHooshvareTurnPolicy.ProviderRequestFailed).WithData("StatusCode", 400);

        CmsHooshvareTurnPolicy.TurnFailureText(
                ex,
                key => key == CmsHooshvareTurnPolicy.ProviderRequestFailed ? readable : key,
                "CmsHooshvare:ReplyFailed")
            .ShouldBe(readable);
    }

    [Fact]
    public void A_generic_provider_failure_keeps_the_caller_fallback()
    {
        var ex = new BusinessException("AI:ProviderRequestFailed").WithData("StatusCode", 400);

        CmsHooshvareTurnPolicy.ProviderFailureCode(ex).ShouldBeNull();
        CmsHooshvareTurnPolicy.TurnFailureText(ex, key => key, "CmsHooshvare:ReplyFailed")
            .ShouldBe("CmsHooshvare:ReplyFailed");
    }

    [Theory]
    [InlineData("en", "AI provider authorization failed: check the workspace API key.")]
    [InlineData("fa", "احراز هویت ارائه‌دهنده هوش مصنوعی ناموفق بود: کلید API فضای کار را بررسی کنید.")]
    [InlineData("ar", "فشل تفويض مزود الذكاء الاصطناعي: تحقق من مفتاح واجهة برمجة التطبيقات لمساحة العمل.")]
    [InlineData("es", "Falló la autorización del proveedor de IA: compruebe la clave de API del espacio de trabajo.")]
    public void Cms_writer_and_seo_have_the_provider_status_text(string culture, string authorization)
    {
        var json = ReadCmsLocalization(culture);
        json.ShouldContain("\"AI:ProviderAuthorizationFailed\": \"" + authorization + "\"");
        json.ShouldContain("\"AI:ProviderRateLimited\":");
        json.ShouldContain("\"AI:ProviderUnavailable\":");
    }

    private static string ReadCmsLocalization(string culture)
    {
        var assembly = typeof(CmsHooshvareTurnPolicy).Assembly;
        var name = Array.Find(
            assembly.GetManifestResourceNames(),
            resource => resource.EndsWith("Localization.Cms." + culture + ".json", StringComparison.Ordinal));
        name.ShouldNotBeNull();
        using var stream = assembly.GetManifestResourceStream(name!);
        stream.ShouldNotBeNull();
        using var reader = new StreamReader(stream!, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
