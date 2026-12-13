namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

/// <summary>
/// Public knowledge-base layout. The host zone resolver returns <see cref="Public"/> for <c>/kb</c>
/// so the page does not use the console shell. Batch B (#454) can use the same layout when delivery
/// returns <c>Delegate=kb</c>.
/// </summary>
public static class KnowledgeBaseLayouts
{
    private static Type? _publicLayout;

    public static Type Public
    {
        get => _publicLayout ?? typeof(Layouts.KnowledgeBasePublicLayout);
        set => _publicLayout = value;
    }
}
