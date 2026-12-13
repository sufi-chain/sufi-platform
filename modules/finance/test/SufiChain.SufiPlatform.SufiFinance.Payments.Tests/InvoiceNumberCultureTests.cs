using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class InvoiceNumberCultureTests
{
    private static readonly Guid Id = Guid.Parse("e614a4da-1111-2222-3333-444444444444");
    private static readonly DateTime Utc = new(2026, 11, 27, 22, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateInvoiceNumber_FaCulture_SameAsInvariant()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = PersianCulture();
            Number().ShouldBe(Expected());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void CreateInvoiceNumber_EnCulture_Gregorian()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Number().ShouldBe("INV-20261127-E614A4DA");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static string Expected() => "INV-20261127-E614A4DA";

    private static string Number()
    {
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(Utc);
        var services = new ServiceCollection();
        services.AddSingleton(clock);
        var probe = new NumberProbe
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
        return probe.Number(Id);
    }

    private static CultureInfo PersianCulture()
    {
        try
        {
            return CultureInfo.GetCultureInfo("fa-IR");
        }
        catch (CultureNotFoundException)
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.DateTimeFormat.Calendar = new PersianCalendar();
            return culture;
        }
    }

    [Volo.Abp.DependencyInjection.DisableConventionalRegistration]
    public sealed class NumberProbe : AdminInvoiceAppService
    {
        public NumberProbe()
            : base(
                Substitute.For<IInvoiceRepository>(),
                SimpleGuidGenerator.Instance,
                new InvoiceVatSettingsReader(
                    Substitute.For<ISettingProvider>(),
                    Substitute.For<ISettingDefinitionManager>(),
                    Substitute.For<ILogger<InvoiceVatSettingsReader>>()))
        {
        }

        public string Number(Guid id) => CreateInvoiceNumber(id);
    }
}
