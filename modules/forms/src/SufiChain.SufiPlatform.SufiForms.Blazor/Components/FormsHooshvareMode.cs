namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

/// <summary>
/// Determines which hooshvare the <see cref="FormsHooshvareWidget"/> connects to.
/// </summary>
public enum FormsHooshvareMode
{
    /// <summary>Read-only MCP tools (list / describe / query / get).</summary>
    Analyst = 0,

    /// <summary>Discovery plus mutation tools; requires confirmation before applying changes.</summary>
    Assistant = 1
}
