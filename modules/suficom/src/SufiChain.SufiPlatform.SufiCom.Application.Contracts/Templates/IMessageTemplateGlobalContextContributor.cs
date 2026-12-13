using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Contributes global variables to template render context.
/// </summary>
public interface IMessageTemplateGlobalContextContributor
{
    Task ContributeAsync(MessageTemplateGlobalContextContributionContext context);
}

public class MessageTemplateGlobalContextContributionContext
{
    public string? Culture { get; set; }

    public string? TemplateKey { get; set; }

    public Dictionary<string, object> GlobalContext { get; } = new(StringComparer.OrdinalIgnoreCase);
}
