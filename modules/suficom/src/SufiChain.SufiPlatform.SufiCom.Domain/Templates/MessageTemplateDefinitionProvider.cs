namespace SufiChain.SufiPlatform.SufiCom.Templates;

/// <summary>
/// Base class for modules to define their message templates
/// Modules inherit from this class and register via MessageTemplateDefinitionOptions
/// Follows ABP pattern similar to PermissionDefinitionProvider and SettingDefinitionProvider
/// </summary>
public abstract class MessageTemplateDefinitionProvider
{
    /// <summary>
    /// Define templates for this module
    /// </summary>
    /// <param name="context">Template definition context</param>
    public abstract void Define(MessageTemplateDefinitionContext context);
}

