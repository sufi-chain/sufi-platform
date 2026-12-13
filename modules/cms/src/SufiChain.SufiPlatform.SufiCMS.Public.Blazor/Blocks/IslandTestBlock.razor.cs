namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Verifies interactive islands inside static CMS pages (the pattern a future <c>store.cart</c> block uses):
/// the button enables once the circuit is live and keeps its own state.
/// </summary>
public partial class IslandTestBlock : CmsBlockComponentBase
{
    protected int Count { get; private set; }

    protected void Increment() => Count++;
}
