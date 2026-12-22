using System.Globalization;

namespace SufiChain.SufiPlatform.CLI.Commands;

/// <summary>
/// Help text for <c>sufi help</c> in English, Persian, Arabic, and Spanish.
/// </summary>
public static class CliHelpText
{
    public static string ForCurrentCulture() => For(CultureInfo.CurrentUICulture);

    public static string For(CultureInfo culture)
    {
        var name = culture.TwoLetterISOLanguageName;
        return name switch
        {
            "fa" => Persian,
            "ar" => Arabic,
            "es" => Spanish,
            _ => English
        };
    }

    public const string English = """
        SufiChain Sufi Platform CLI
        Scaffolds a Sufi Platform solution. No console login and no licence prompt.

        Commands:
          new <name>    Creates a new Sufi Platform solution
          list          Lists available templates
          help          Shows this help
          version       Shows the CLI version

        Options for new:
          -d, --database          Database provider: ef or mongo (default: mongo)
          --tiered                Separate API and Auth hosts (default: false)
          --solution-kind         webapp or layered (default: layered)
          --modules               Additional module keys
          --exclude-modules       Remove modules from the default profile
          --no-default-modules    Platform foundation only
          --include-website       Optional Blazor.WebSite host (tiered only)
          -o, --output            Output directory
          --list-modules          List modules and exit
          --no-interactive        Disable the wizard; requires NAME

        sufi new does not ask you to sign in and does not write licensing settings.
        ModuleCatalog offers every published module, including:
          ai-hooshvare, branding, cms, crm, dashboard,
          finance, forms, helpdesk, com
        """;

    public const string Persian = """
        رابط خط فرمان صوفی پلتفرم
        یک راهکار صوفی می‌سازد. ورود به کنسول و درخواست مجوز ندارد.

        فرمان‌ها:
          new <name>    ساخت راهکار تازه
          list          فهرست قالب‌ها
          help          همین راهنما
          version       نسخه ابزار

        گزینه‌های new:
          -d, --database          پایگاه داده: ef یا mongo (پیش‌فرض: mongo)
          --tiered                میزبان جدا برای API و Auth
          --solution-kind         webapp یا layered
          --modules               کلید ماژول‌های اضافه
          --exclude-modules       حذف از نمایه پیش‌فرض
          --no-default-modules    فقط پایه پلتفرم
          --include-website       میزبان وب‌سایت اختیاری (فقط tiered)
          -o, --output            پوشه خروجی
          --list-modules          فهرست ماژول‌ها و خروج
          --no-interactive        ویزارد را خاموش می‌کند؛ NAME لازم است

        sufi new ورود نمی‌خواهد و تنظیم مجوز نمی‌نویسد.
        ModuleCatalog همه ماژول‌های منتشرشده را دارد، از جمله:
          ai-hooshvare, branding, cms, crm, dashboard,
          finance, forms, helpdesk, com
        """;

    public const string Arabic = """
        واجهة سطر أوامر صوفي
        تنشئ حلاً على منصة صوفي. لا تسجيل دخول ولا طلب ترخيص.

        الأوامر:
          new <name>    إنشاء حل جديد
          list          عرض القوالب
          help          هذه المساعدة
          version       إصدار الأداة

        خيارات new:
          -d, --database          قاعدة البيانات: ef أو mongo (الافتراضي: mongo)
          --tiered                مضيف منفصل لواجهة API والمصادقة
          --solution-kind         webapp أو layered
          --modules               مفاتيح وحدات إضافية
          --exclude-modules       إزالة وحدات من الملف الافتراضي
          --no-default-modules    أساس المنصة فقط
          --include-website       موقع اختياري (layered tiered فقط)
          -o, --output            مجلد الإخراج
          --list-modules          عرض الوحدات ثم الخروج
          --no-interactive        يعطّل المعالج؛ يتطلب NAME

        لا يطلب sufi new تسجيل الدخول ولا يكتب إعدادات ترخيص.
        يعرض ModuleCatalog كل الوحدات المنشورة، ومنها:
          ai-hooshvare, branding, cms, crm, dashboard,
          finance, forms, helpdesk, com
        """;

    public const string Spanish = """
        CLI de Sufi Platform
        Crea una solución de Sufi Platform. No pide inicio de sesión ni licencia.

        Comandos:
          new <name>    Crea una solución nueva
          list          Lista las plantillas
          help          Muestra esta ayuda
          version       Muestra la versión

        Opciones de new:
          -d, --database          Base de datos: ef o mongo (predeterminado: mongo)
          --tiered                Hosts separados de API y Auth
          --solution-kind         webapp o layered
          --modules               Claves de módulos adicionales
          --exclude-modules       Quita módulos del perfil predeterminado
          --no-default-modules    Solo la base de la plataforma
          --include-website       Host web opcional (solo tiered)
          -o, --output            Directorio de salida
          --list-modules          Lista los módulos y termina
          --no-interactive        Desactiva el asistente; requiere NAME

        sufi new no pide iniciar sesión y no escribe ajustes de licencia.
        ModuleCatalog ofrece todos los módulos publicados, entre ellos:
          ai-hooshvare, branding, cms, crm, dashboard,
          finance, forms, helpdesk, com
        """;
}
