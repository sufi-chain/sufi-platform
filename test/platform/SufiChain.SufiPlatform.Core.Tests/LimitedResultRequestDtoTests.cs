using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Localization.Resources.SufiDdd;
using Volo.Abp.Localization;
using Xunit;

using CultureHelper = Volo.Abp.Localization.CultureHelper;

namespace SufiChain.SufiPlatform.Core.Tests;

public class LimitedResultRequestDtoTests : SufiCoreTestBase
{
    [Fact]
    public void MaxResultCount_above_the_server_limit_fails_validation()
    {
        var dto = new LimitedResultRequestDto
        {
            MaxResultCount = LimitedResultRequestDto.MaxMaxResultCount + 1
        };
        var results = new List<ValidationResult>();
        var context = new ValidationContext(dto, GetRequiredService<IServiceProvider>(), null);

        Validator.TryValidateObject(dto, context, results, validateAllProperties: true).ShouldBeFalse();
        results.ShouldContain(result => result.MemberNames.Contains(nameof(LimitedResultRequestDto.MaxResultCount)));
    }

    [Fact]
    public void Product_cultures_localize_the_max_result_count_message()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            using (CultureHelper.Use(CultureInfo.GetCultureInfo(culture)))
            {
                var localizer = GetRequiredService<IStringLocalizer<SufiDddApplicationContractsResource>>();
                var text = localizer["MaxResultCountExceededExceptionMessage"].Value;
                text.ShouldNotBeNullOrWhiteSpace();
                text.ShouldNotBe("MaxResultCountExceededExceptionMessage");
            }
        }
    }
}
