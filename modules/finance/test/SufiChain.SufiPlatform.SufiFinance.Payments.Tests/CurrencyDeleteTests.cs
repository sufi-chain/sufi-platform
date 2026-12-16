using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Tests;

public class CurrencyDeleteTests
{
    [Fact]
    public async Task Delete_unused_currency_removes_it()
    {
        var currency = new Currency(Guid.NewGuid(), null, "XYZ", "Xyz", "x", 0);
        var repository = Substitute.For<ISufiFinanceCurrencyRepository>();
        repository.GetAsync(currency.Id).Returns(currency);
        repository.IsReferencedAsBaseUnitAsync(currency.Code, currency.Id).Returns(false);
        var service = Create(repository);

        await service.DeleteAsync(currency.Id);

        await repository.Received(1).DeleteAsync(currency, true);
    }

    [Fact]
    public async Task Delete_currency_used_as_base_unit_is_refused()
    {
        var currency = new Currency(Guid.NewGuid(), null, "IRR", "Rial", "﷼", 0);
        var repository = Substitute.For<ISufiFinanceCurrencyRepository>();
        repository.GetAsync(currency.Id).Returns(currency);
        repository.IsReferencedAsBaseUnitAsync(currency.Code, currency.Id).Returns(true);
        var service = Create(repository);

        var error = await Should.ThrowAsync<BusinessException>(() => service.DeleteAsync(currency.Id));

        error.Code.ShouldBe(SufiFinanceErrorCodes.CurrencyInUse);
        await repository.DidNotReceive().DeleteAsync(Arg.Any<Currency>(), Arg.Any<bool>());
    }

    private static SufiFinanceCurrencyAppService Create(ISufiFinanceCurrencyRepository repository)
    {
        var service = new SufiFinanceCurrencyAppService(
            repository,
            new SufiFinanceCurrencyManager(repository, SimpleGuidGenerator.Instance, Substitute.For<ICurrentTenant>()));
        Wire(service);
        return service;
    }

    private static void Wire(object target)
    {
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        target.GetType().GetProperty("LazyServiceProvider")!.SetValue(target, lazy);
    }
}
