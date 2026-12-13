using System.Collections.Generic;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Blocks
{
    /// <summary>
    /// sufi-chain#340: the values a block parameter of <see cref="Kind"/> can take on this site, for example the
    /// tenant's published forms for the form block. cms.list_blocks returns them, so an assistant can fill a required
    /// id instead of giving up. Implementations run as the current user and tenant and list only what that user may see.
    /// </summary>
    public interface ICmsBlockParameterValueSource
    {
        CmsBlockParameterKind Kind { get; }

        Task<IReadOnlyList<CmsBlockParameterValue>> GetValuesAsync();
    }

    public class CmsBlockParameterValue
    {
        /// <summary>The attribute value to write, for example a form key.</summary>
        public string Value { get; set; } = string.Empty;

        public string Label { get; set; } = string.Empty;
    }
}
