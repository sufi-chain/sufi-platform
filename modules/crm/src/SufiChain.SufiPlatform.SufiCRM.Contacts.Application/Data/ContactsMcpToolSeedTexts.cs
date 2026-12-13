using SufiChain.SufiPlatform.SufiCRM.Contacts.Onboarding;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Data;

/// <summary>
/// Culture-specific MCP tool labels for CRM Contacts onboarding tools.
/// </summary>
public static class ContactsMcpToolSeedTexts
{
    private static readonly Dictionary<string, ContactsMcpToolSeedTextSet> Texts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ContactOnboardingMcpToolNames.SendOtp] = new ContactsMcpToolSeedTextSet(
                DisplayNames: Cultures(
                    fa: "ارسال کد تأیید",
                    en: "Send verification code",
                    ar: "إرسال رمز التحقق",
                    es: "Enviar código de verificación"),
                Descriptions: Cultures(
                    fa: "کد تأیید ثبت‌نام را به موبایل تأییدشدهٔ مخاطب می‌فرستد. شماره را از کاربر نپرس. فیلد کپچا نفرست. مخاطب باید اول بررسی امنیتی داخل چت را کامل کند.",
                    en: "Sends a registration verification code to the onboarding contact's verified mobile phone. Do not ask for a phone number. Do not pass captcha fields. The contact must complete the security check in the chat first.",
                    ar: "يرسل رمز تحقق للتسجيل إلى هاتف جهة الاتصال المتحقق. لا تطلب رقم الهاتف من المستخدم.",
                    es: "Envía un código de verificación de registro al móvil verificado del contacto. No pida el número de teléfono al usuario.")),

            [ContactOnboardingMcpToolNames.VerifyOtp] = new ContactsMcpToolSeedTextSet(
                DisplayNames: Cultures(
                    fa: "بررسی کد تأیید",
                    en: "Check verification code",
                    ar: "التحقق من الرمز",
                    es: "Comprobar código de verificación"),
                Descriptions: Cultures(
                    fa: "کدی که مخاطب در چت نوشته را بررسی می‌کند و توکن ثبت‌نام برمی‌گرداند.",
                    en: "Checks the verification code the contact typed in chat and returns a registration token.",
                    ar: "يتحقق من الرمز الذي كتبه جهة الاتصال في الدردشة ويعيد رمز تسجيل.",
                    es: "Comprueba el código de verificación que el contacto escribió en el chat y devuelve un token de registro.")),

            [ContactOnboardingMcpToolNames.RegisterUser] = new ContactsMcpToolSeedTextSet(
                DisplayNames: Cultures(
                    fa: "ایجاد حساب",
                    en: "Create account",
                    ar: "إنشاء الحساب",
                    es: "Crear cuenta"),
                Descriptions: Cultures(
                    fa: "مخاطب رو به‌عنوان کاربر ثبت می‌کنه، یه رمز تصادفی می‌سازه و نام کاربری و رمز رو با پیامک می‌فرسته.",
                    en: "Registers the onboarding contact as a user, generates a strong password, and SMSes credentials to the verified phone.",
                    ar: "يسجل جهة الاتصال كمستخدم، ينشئ كلمة مرور قوية، ويرسل بيانات الدخول عبر رسالة نصية.",
                    es: "Registra al contacto como usuario, genera una contraseña segura y envía credenciales por SMS.")),

            [ContactOnboardingMcpToolNames.Complete] = new ContactsMcpToolSeedTextSet(
                DisplayNames: Cultures(
                    fa: "تکمیل ثبت‌نام",
                    en: "Finish sign-up",
                    ar: "إنهاء التسجيل",
                    es: "Finalizar el registro"),
                Descriptions: Cultures(
                    fa: "عضویت رو تموم می‌کنه: نشست چت رو به کاربر وصل می‌کنه، دعوت‌نامه رو باطل می‌کنه و رویداد تکمیل رو منتشر می‌کنه.",
                    en: "Finalizes onboarding: links chat session to the new user, revokes the invitation token, and emits ContactOnboardingCompletedEto.",
                    ar: "ينهي التسجيل: يربط جلسة الدردشة بالمستخدم الجديد، يلغي رمز الدعوة، وينشر حدث الإكمال.",
                    es: "Finaliza la incorporación: vincula la sesión de chat al nuevo usuario, revoca la invitación y emite el evento de finalización."))
        };

    public static ContactsMcpToolSeedTextSet Get(string toolName)
    {
        return Texts.TryGetValue(toolName, out var textSet)
            ? textSet
            : throw new KeyNotFoundException($"Missing MCP seed texts for tool '{toolName}'.");
    }

    private static IReadOnlyDictionary<string, string> Cultures(string fa, string en, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = fa,
            ["en"] = en,
            ["ar"] = ar,
            ["es"] = es
        };
}

public sealed record ContactsMcpToolSeedTextSet(
    IReadOnlyDictionary<string, string> DisplayNames,
    IReadOnlyDictionary<string, string> Descriptions);
