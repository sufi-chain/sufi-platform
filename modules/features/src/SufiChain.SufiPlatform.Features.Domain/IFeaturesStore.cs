using System.Collections.Generic;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.Features;

public interface IFeaturesStore
{
    Task<string> GetOrNullAsync(string name, string providerName, string providerKey);

    /// <summary>Every stored value for one provider, in one read. Names with no row are absent.</summary>
    Task<Dictionary<string, string?>> GetAllAsync(string providerName, string providerKey);

    Task SetAsync(string name, string value, string providerName, string providerKey);

    Task DeleteAsync(string name, string providerName, string providerKey);
}
