namespace SufiChain.SufiPlatform.SufiCom.Templates;

public class TenantProvisioningCompletedTemplateDefinitionProvider : MessageTemplateDefinitionProvider
{
    public const string CompletedInApp = "SufiSaas.TenantProvisioning.Completed.InApp";

    public override void Define(MessageTemplateDefinitionContext context)
    {
        context.Add(new MessageTemplateDefinition
        {
            Key = CompletedInApp,
            Channel = MessageChannel.Push,
            Description = "Owner-only tenant provisioning notice without credentials",
            LocalizedContents =
            {
                ["en"] = """
                    Workspace {{tenantName}} is ready at {{tenantHost}}.
                    Username: {{userName}}
                    Sign in: {{loginUrl}}
                    The administrator must change the password on first sign-in. If you did not set a password during approval, reset it from the workspace request.
                    """,
                ["fa"] = """
                    فضای کاری {{tenantName}} در {{tenantHost}} آماده است.
                    نام کاربری: {{userName}}
                    ورود: {{loginUrl}}
                    مدیر باید در اولین ورود رمز عبور را تغییر دهد. اگر هنگام تأیید رمز عبور تعیین نکرده‌اید، آن را از درخواست فضای کاری بازنشانی کنید.
                    """,
                ["ar"] = """
                    مساحة العمل {{tenantName}} جاهزة على {{tenantHost}}.
                    اسم المستخدم: {{userName}}
                    تسجيل الدخول: {{loginUrl}}
                    يجب على المسؤول تغيير كلمة المرور عند أول تسجيل دخول. إذا لم تُعيّن كلمة مرور أثناء الموافقة، فأعد تعيينها من طلب مساحة العمل.
                    """,
                ["es"] = """
                    El espacio de trabajo {{tenantName}} está listo en {{tenantHost}}.
                    Usuario: {{userName}}
                    Iniciar sesión: {{loginUrl}}
                    El administrador debe cambiar la contraseña en el primer inicio de sesión. Si no estableció una contraseña durante la aprobación, restablézcala desde la solicitud del espacio de trabajo.
                    """
            },
            Variables =
            {
                new TemplateVariableDefinition("tenantName", "Tenant display name", isRequired: true),
                new TemplateVariableDefinition("tenantHost", "Tenant hostname", isRequired: true),
                new TemplateVariableDefinition("userName", "Tenant administrator username", isRequired: true),
                new TemplateVariableDefinition("loginUrl", "Tenant sign-in URL", isRequired: true)
            }
        });
    }
}
