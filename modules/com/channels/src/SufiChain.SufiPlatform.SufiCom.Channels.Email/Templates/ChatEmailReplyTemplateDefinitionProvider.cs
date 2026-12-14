using SufiChain.SufiPlatform.SufiCom.Localization;
using SufiChain.SufiPlatform.TextTemplating;
using Volo.Abp.Localization;

namespace SufiChain.SufiPlatform.SufiCom.Channels.Email.Templates;

public class EmailReplyTemplateDefinitionProvider : TemplateDefinitionProvider
{
    public override void Define(ITemplateDefinitionContext context)
    {
        context.Add(
            new TemplateDefinition(
                EmailTemplateNames.Reply,
                displayName: LocalizableString.Create<SufiComResource>("TextTemplate:Chat.Email.Reply"),
                layout: null,
                localizationResource: typeof(SufiComResource),
                defaultCultureName: "en"
            ).WithVirtualFilePath("/Templates/ChatEmailReply", isInlineLocalized: false));
    }
}
