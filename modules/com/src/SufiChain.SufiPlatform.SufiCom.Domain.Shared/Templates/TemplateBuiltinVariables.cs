namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Built-in global variables available at render time.
/// </summary>
public static class TemplateBuiltinVariables
{
    public static IReadOnlyList<TemplateBuiltinVariable> All { get; } = new[]
    {
        new TemplateBuiltinVariable("TenantName", "TemplateBuiltin:TenantName"),
        new TemplateBuiltinVariable("TenantId", "TemplateBuiltin:TenantId"),
        new TemplateBuiltinVariable("Culture", "TemplateBuiltin:Culture"),
        new TemplateBuiltinVariable("Now", "TemplateBuiltin:Now"),
        new TemplateBuiltinVariable("UtcNow", "TemplateBuiltin:UtcNow")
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
