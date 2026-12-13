namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Built-in global variables available at render time.
/// </summary>
public static class TemplateBuiltinVariables
{
    public static IReadOnlyList<TemplateBuiltinVariable> All { get; } = new[]
    {
        new TemplateBuiltinVariable("TenantName", "Current tenant display name"),
        new TemplateBuiltinVariable("TenantId", "Current tenant identifier"),
        new TemplateBuiltinVariable("Culture", "Template render culture"),
        new TemplateBuiltinVariable("Now", "Current local date/time"),
        new TemplateBuiltinVariable("UtcNow", "Current UTC date/time")
    };
}

public sealed class TemplateBuiltinVariable
{
    public TemplateBuiltinVariable(string key, string description)
    {
        Key = key;
        Description = description;
    }

    public string Key { get; }
    public string Description { get; }
}
