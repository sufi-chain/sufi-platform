using Volo.Abp;

namespace SufiChain.SufiPlatform.Features;

[Serializable]
public class FeatureValueInvalidException : BusinessException
{
    public string FeatureName { get; }

    public string? RejectedValue { get; }

    public FeatureValueInvalidException(string featureName, string? value)
        : base(
            FeaturesDomainErrorCodes.FeatureValueInvalid,
            $"Feature '{featureName}' rejected the value '{value}'.")
    {
        FeatureName = featureName;
        RejectedValue = value;
        WithData("0", featureName);
        WithData("FeatureName", featureName);
        WithData("Value", value ?? string.Empty);
    }
}
