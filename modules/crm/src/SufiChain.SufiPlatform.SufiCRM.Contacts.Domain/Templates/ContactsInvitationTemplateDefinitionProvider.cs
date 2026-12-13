using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Templates;

/// <summary>
/// Seeds default CRM contact invitation message templates into Communications.
/// </summary>
public class ContactsInvitationTemplateDefinitionProvider : MessageTemplateDefinitionProvider
{
    public const string InvitationKey = "CRM.Contacts.Invitation";
    public const string InvitationSmsKey = "CRM.Contacts.Invitation.Sms";
    public const string OnboardingCredentialsKey = "CRM.Contacts.Onboarding.Credentials";

    public override void Define(MessageTemplateDefinitionContext context)
    {
        context.Add(new MessageTemplateDefinition
        {
            Key = InvitationKey,
            Channel = MessageChannel.Email,
            Description = "CRM contact onboarding invitation (email)",
            LocalizedContents =
            {
                ["en"] = """
                    <p>Hello {{firstName}},</p>
                    <p>You have been invited to get started. Open your personalized onboarding chat:</p>
                    <p><a href="{{invitationUrl}}">{{invitationUrl}}</a></p>
                    """,
                ["fa"] = """
                    <div dir="rtl">
                    <p>سلام {{firstName}}،</p>
                    <p>دعوت شدی که شروع کنی. لینک گفتگوی اختصاصی عضویتت اینجاست:</p>
                    <p><a href="{{invitationUrl}}">{{invitationUrl}}</a></p>
                    </div>
                    """,
                ["ar"] = """
                    <div dir="rtl">
                    <p>مرحباً {{firstName}}،</p>
                    <p>تمت دعوتك للبدء. افتح محادثة الترحيب المخصصة لك:</p>
                    <p><a href="{{invitationUrl}}">{{invitationUrl}}</a></p>
                    </div>
                    """,
                ["es"] = """
                    <p>Hola {{firstName}},</p>
                    <p>Has sido invitado a comenzar. Abre tu chat de incorporación personalizado:</p>
                    <p><a href="{{invitationUrl}}">{{invitationUrl}}</a></p>
                    """
            },
            Variables =
            {
                new TemplateVariableDefinition("invitationUrl", "Personalized onboarding chat URL", isRequired: true),
                new TemplateVariableDefinition("firstName", "Contact first name"),
                new TemplateVariableDefinition("surname", "Contact surname")
            }
        });

        context.Add(new MessageTemplateDefinition
        {
            Key = InvitationSmsKey,
            Channel = MessageChannel.SMS,
            Description = "CRM contact onboarding invitation (SMS)",
            LocalizedContents =
            {
                ["en"] = "Hello {{firstName}}, start onboarding: {{invitationUrl}}",
                ["fa"] = "سلام {{firstName}}، لینک عضویتت: {{invitationUrl}}",
                ["ar"] = "مرحباً {{firstName}}، ابدأ الترحيب: {{invitationUrl}}",
                ["es"] = "Hola {{firstName}}, inicia la incorporación: {{invitationUrl}}"
            },
            Variables =
            {
                new TemplateVariableDefinition("invitationUrl", "Personalized onboarding chat URL", isRequired: true),
                new TemplateVariableDefinition("firstName", "Contact first name"),
                new TemplateVariableDefinition("surname", "Contact surname")
            }
        });

        context.Add(new MessageTemplateDefinition
        {
            Key = OnboardingCredentialsKey,
            Channel = MessageChannel.SMS,
            Description = "CRM contact onboarding credentials (SMS)",
            LocalizedContents =
            {
                ["en"] = "Your account is ready. Username: {{userName}} Password: {{password}}",
                ["fa"] = "حساب شما آماده است. نام کاربری: {{userName}} رمز عبور: {{password}}",
                ["ar"] = "حسابك جاهز. اسم المستخدم: {{userName}} كلمة المرور: {{password}}",
                ["es"] = "Tu cuenta está lista. Usuario: {{userName}} Contraseña: {{password}}"
            },
            Variables =
            {
                new TemplateVariableDefinition("userName", "Generated username", isRequired: true),
                new TemplateVariableDefinition("password", "Generated password", isRequired: true)
            }
        });
    }
}
