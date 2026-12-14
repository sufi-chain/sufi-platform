using System.Globalization;
using Volo.Abp.Validation.StringValues;

namespace SufiChain.SufiPlatform.Features;

/// <summary>
/// Non-negative integer text, including values above <see cref="int.MaxValue"/>.
/// Zero remains a valid unlimited sentinel. ABP's numeric validator only accepts
/// <see cref="int"/>, so multi-gigabyte storage caps cannot use it.
/// </summary>
[Serializable]
[ValueValidator("NON_NEGATIVE_LONG")]
public class NonNegativeLongValueValidator : ValueValidatorBase
{
    public override bool IsValid(object? value)
    {
        if (value is long number)
        {
            return number >= 0;
        }

        if (value is int integer)
        {
            return integer >= 0;
        }

        return value is string text &&
               long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) &&
               parsed >= 0;
    }
}
