using System.Globalization;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Inbox;

public class InboxSaasNotificationPresentationTests
{
    [Fact]
    public void Stored_english_host_title_maps_to_the_saas_key()
    {
        InboxSaasNotificationPresentation
            .InferTitleKey("Tenant AI credits exhausted: Demo")
            .ShouldBe("AiCredits:HostLimitTitle");
        InboxSaasNotificationPresentation
            .InferTenantName("Tenant AI credits exhausted: Demo", null)
            .ShouldBe("Demo");
    }

    [Fact]
    public void Display_replaces_the_stored_english_title_from_the_template_key()
    {
        var dto = new InboxNotificationDto
        {
            Source = "SufiSaas",
            Category = "AiCredits",
            Title = "Tenant AI credits exhausted: Demo",
            Body = "Tenant Demo has used 100% of its AI credits this period."
        };
        dto.ExtraProperties["TitleKey"] = "AiCredits:HostLimitTitle";
        dto.ExtraProperties["BodyKey"] = "AiCredits:HostLimitBody";
        dto.ExtraProperties["TenantName"] = "Demo";

        using (CultureHelper.Use(new CultureInfo("fa")))
        {
            InboxSaasNotificationPresentation.ApplyDisplay(dto, new StubFactory());
        }

        dto.Title.ShouldBe("اعتبار تمام شد: Demo");
        dto.Body.ShouldBe("مستأجر Demo تمام شد.");
    }

    [Fact]
    public void Display_leaves_non_saas_rows_alone()
    {
        var dto = new InboxNotificationDto
        {
            Source = "Other",
            Title = "Tenant AI credits exhausted: Demo"
        };

        InboxSaasNotificationPresentation.ApplyDisplay(dto, new StubFactory());
        dto.Title.ShouldBe("Tenant AI credits exhausted: Demo");
    }

    private sealed class StubFactory : IStringLocalizerFactory, IAbpStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new StubLocalizer();

        public IStringLocalizer Create(string baseName, string location) => new StubLocalizer();

        public IStringLocalizer? CreateDefaultOrNull() => null;

        public IStringLocalizer? CreateByResourceNameOrNull(string resourceName) =>
            resourceName == "SufiSaas" ? new StubLocalizer() : null;

        public Task<IStringLocalizer?> CreateByResourceNameOrNullAsync(string resourceName) =>
            Task.FromResult(CreateByResourceNameOrNull(resourceName));
    }

    private sealed class StubLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => this[name, Array.Empty<object>()];

        public LocalizedString this[string name, params object[] arguments]
        {
            get
            {
                var text = name switch
                {
                    "AiCredits:HostLimitTitle" => "اعتبار تمام شد: {0}",
                    "AiCredits:HostLimitBody" => "مستأجر {0} تمام شد.",
                    _ => name
                };
                if (arguments.Length > 0)
                {
                    text = string.Format(CultureInfo.InvariantCulture, text, arguments);
                }

                return new LocalizedString(name, text, resourceNotFound: name == text);
            }
        }

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            Array.Empty<LocalizedString>();
    }
}
