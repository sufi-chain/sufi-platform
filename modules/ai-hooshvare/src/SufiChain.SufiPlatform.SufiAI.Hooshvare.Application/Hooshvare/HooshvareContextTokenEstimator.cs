using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareContextTokenEstimator : ITransientDependency
{
    public virtual int EstimateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return Math.Max(1, (int)Math.Ceiling(text.Length / 4m));
    }

    public virtual int EstimateMessages(IEnumerable<SufiAIChatMessage> messages)
    {
        return messages.Sum(message => EstimateText(message.Content) + 4);
    }
}
