using Shouldly;
using SufiChain.SufiPlatform.Features;
using Xunit;

namespace SufiChain.SufiPlatform.Features.Tests;

public class NonNegativeLongValueValidatorTests
{
    private readonly NonNegativeLongValueValidator _validator = new();

    [Theory]
    [InlineData("0")]
    [InlineData("5368709120")]
    [InlineData("107374182400")]
    public void Accepts_non_negative_integer_text_including_values_above_int_max(string value)
    {
        _validator.IsValid(value).ShouldBeTrue();
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("not-a-number")]
    [InlineData("")]
    [InlineData("+1")]
    public void Rejects_negative_fractional_and_non_numeric_text(string value)
    {
        _validator.IsValid(value).ShouldBeFalse();
    }

    [Fact]
    public void Accepts_non_negative_numeric_clr_values()
    {
        _validator.IsValid(0L).ShouldBeTrue();
        _validator.IsValid((long)int.MaxValue + 1).ShouldBeTrue();
        _validator.IsValid(0).ShouldBeTrue();
        _validator.IsValid(-1L).ShouldBeFalse();
        _validator.IsValid(-1).ShouldBeFalse();
    }
}
