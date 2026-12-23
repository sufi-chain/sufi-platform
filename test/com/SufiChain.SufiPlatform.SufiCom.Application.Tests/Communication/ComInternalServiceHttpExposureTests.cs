using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Communication;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Communication;

public class ComInternalServiceHttpExposureTests
{
    [Theory]
    [InlineData(typeof(SmsProviderFactory))]
    [InlineData(typeof(VoiceProviderFactory))]
    [InlineData(typeof(TemplateRenderingService))]
    public void Internal_resolvers_are_not_published_as_http_apis(Type serviceType)
    {
        var attribute = serviceType.GetCustomAttribute<RemoteServiceAttribute>();
        attribute.ShouldNotBeNull();
        attribute!.IsEnabled.ShouldBeFalse();
    }

    [Theory]
    [InlineData(nameof(SufiComService.SendSmsAsync))]
    [InlineData(nameof(SufiComService.SendVoiceCallAsync))]
    public void Outbound_send_methods_are_not_published_as_http_apis(string methodName)
    {
        var method = typeof(SufiComService).GetMethod(methodName);
        method.ShouldNotBeNull();
        var attribute = method!.GetCustomAttribute<RemoteServiceAttribute>();
        attribute.ShouldNotBeNull();
        attribute!.IsEnabled.ShouldBeFalse();
    }

    [Fact]
    public void Delivery_status_stays_on_the_http_surface()
    {
        var method = typeof(SufiComService).GetMethod(nameof(SufiComService.GetDeliveryStatusAsync));
        method.ShouldNotBeNull();
        method!.GetCustomAttribute<RemoteServiceAttribute>().ShouldBeNull();
    }
}
