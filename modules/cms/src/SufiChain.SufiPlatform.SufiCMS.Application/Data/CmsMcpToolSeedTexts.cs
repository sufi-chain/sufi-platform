using Tools = SufiChain.SufiPlatform.SufiCMS.SufiCMSHooshvareKeys.Tools;

namespace SufiChain.SufiPlatform.SufiCMS.Data;

/// <summary>
/// Culture-specific MCP tool labels for the SufiCMS Hooshvare tools.
/// </summary>
public static class CmsMcpToolSeedTexts
{
    public static IReadOnlyList<string> ToolNames { get; } = Tools.SiteBuilderTools
        .Concat(Tools.WriterTools)
        .Concat(Tools.SiteOpsTools)
        .Distinct(StringComparer.Ordinal)
        .ToList();

    private static readonly Dictionary<string, CmsMcpToolSeedTextSet> Texts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [Tools.GetSiteContext] = Set(
                Cultures("خواندن سیستم طراحی سایت", "Read site design system", "قراءة نظام تصميم الموقع", "Leer el sistema de diseño"),
                Cultures(
                    "توکن‌های طراحی (رنگ، فاصله، شعاع و اندازه)، کلاس‌های CSS، زبان‌ها و قواعد نگارش سایت را برمی‌گرداند. از همین توکن‌ها استفاده کن.",
                    "Returns the site's design tokens (color, spacing, radius, and type size), CSS classes, languages and authoring rules. Use those tokens.",
                    "يعيد رموز التصميم (اللون والمسافة ونصف القطر والحجم) وفئات CSS واللغات وقواعد التأليف. استخدم هذه الرموز.",
                    "Devuelve los tokens de diseño (color, espaciado, radio y tamaño), las clases CSS, los idiomas y las reglas de autoría. Usa esos tokens.")),
            [Tools.ListBlocks] = Set(
                Cultures("فهرست بلوک‌های پویا", "List dynamic blocks", "عرض الكتل الديناميكية", "Listar bloques dinámicos"),
                Cultures(
                    "بلوک‌های قابل استفاده در HTML صفحه را با پارامترها و مقدارهای مجازشان (مثل فرم‌های منتشرشده) فهرست می‌کند.",
                    "Lists the blocks that can be used in page HTML, with their parameters and allowed values such as published forms.",
                    "يعرض الكتل التي يمكن استخدامها في HTML الصفحة مع معلماتها وقيمها المسموح بها مثل النماذج المنشورة.",
                    "Enumera los bloques que se pueden usar en el HTML de la página, con sus parámetros y valores permitidos, como los formularios publicados.")),
            [Tools.ListPages] = Set(
                Cultures("فهرست صفحه‌ها", "List pages", "عرض الصفحات", "Listar páginas"),
                Cultures(
                    "صفحه‌ها، نوشته‌ها، قالب‌ها و بخش‌های مشترک را با وضعیتشان فهرست می‌کند.",
                    "Lists pages, posts, templates and partials with their status.",
                    "يعرض الصفحات والمقالات والقوالب والأجزاء المشتركة مع حالتها.",
                    "Enumera páginas, entradas, plantillas y parciales con su estado.")),
            [Tools.GetPage] = Set(
                Cultures("خواندن صفحه", "Read page", "قراءة الصفحة", "Leer página"),
                Cultures(
                    "عنوان، فیلدهای سئو و طرح کلی بخش‌های پیش‌نویس را برمی‌گرداند. استایل صفحه با font-face، فونت، جهت و چپ/راست همان‌طور که نوشته شده به زبان‌های دیگر کپی می‌شود.",
                    "Returns a page's title, SEO fields and draft section outline. Page CSS is copied to every language as authored, including font-face, font, direction, and left/right.",
                    "يعيد عنوان الصفحة وحقول SEO ومخطط أقسام المسودة. يُنسخ CSS الصفحة إلى كل اللغات كما كُتب، بما فيه font-face والخط والاتجاه واليسار/اليمين.",
                    "Devuelve el título, los campos SEO y el esquema de secciones del borrador. El CSS de la página se copia a cada idioma tal como se escribió, incluido font-face, la fuente, la dirección y left/right.")),
            [Tools.GetSection] = Set(
                Cultures("خواندن بخش صفحه", "Read page section", "قراءة قسم الصفحة", "Leer sección de página"),
                Cultures(
                    "HTML یک بخش از پیش‌نویس صفحه را برمی‌گرداند.",
                    "Returns the HTML of one section of a page draft.",
                    "يعيد HTML قسم واحد من مسودة الصفحة.",
                    "Devuelve el HTML de una sección del borrador de una página.")),
            [Tools.ListTags] = Set(
                Cultures("فهرست برچسب‌ها", "List tags", "عرض الوسوم", "Listar etiquetas"),
                Cultures(
                    "برچسب‌های موجود CMS را فهرست می‌کند.",
                    "Lists the existing CMS tags.",
                    "يعرض وسوم CMS الموجودة.",
                    "Enumera las etiquetas existentes del CMS.")),
            [Tools.MediaSearch] = Set(
                Cultures("جست‌وجوی رسانه", "Search media", "البحث في الوسائط", "Buscar medios"),
                Cultures(
                    "کتابخانهٔ رسانهٔ سایت را بر اساس نام، متن جایگزین یا برچسب جست‌وجو می‌کند.",
                    "Searches the site media library by name, alt text or tag.",
                    "يبحث في مكتبة وسائط الموقع حسب الاسم أو النص البديل أو الوسم.",
                    "Busca en la biblioteca de medios del sitio por nombre, texto alternativo o etiqueta.")),
            [Tools.MediaDescribe] = Set(
                Cultures("جزئیات رسانه", "Describe media", "تفاصيل الوسائط", "Detalles del medio"),
                Cultures(
                    "جزئیات یک فایل رسانه و تعداد صفحه‌هایی که از آن استفاده می‌کنند را برمی‌گرداند.",
                    "Returns details of one media file and how many pages use it.",
                    "يعيد تفاصيل ملف وسائط وعدد الصفحات التي تستخدمه.",
                    "Devuelve los detalles de un archivo multimedia y cuántas páginas lo usan.")),
            [Tools.MediaUsage] = Set(
                Cultures("کاربرد رسانه", "Media usage", "استخدام الوسائط", "Uso del medio"),
                Cultures(
                    "صفحه‌هایی را که از یک فایل رسانه استفاده می‌کنند فهرست می‌کند.",
                    "Lists the pages that use a media file.",
                    "يعرض الصفحات التي تستخدم ملف وسائط.",
                    "Enumera las páginas que usan un archivo multimedia.")),
            [Tools.SeoAudit] = Set(
                Cultures("بررسی سئو", "SEO audit", "تدقيق SEO", "Auditoría SEO"),
                Cultures(
                    "عنوان‌ها و توضیح‌های گم‌شده، طولانی یا تکراری و مشکلات نمایه‌سازی را پیدا می‌کند.",
                    "Finds missing, long or duplicate titles and descriptions and indexing problems.",
                    "يكتشف العناوين والأوصاف المفقودة أو الطويلة أو المكررة ومشكلات الفهرسة.",
                    "Detecta títulos y descripciones ausentes, largos o duplicados y problemas de indexación.")),
            [Tools.AccessibilityAudit] = Set(
                Cultures("بررسی دسترس‌پذیری", "Accessibility audit", "تدقيق إمكانية الوصول", "Auditoría de accesibilidad"),
                Cultures(
                    "تصاویر بدون متن جایگزین، مشکلات سرفصل، پیوندهای خالی و کنتراست کم را پیدا می‌کند.",
                    "Finds images without alt text, heading problems, empty links and low contrast.",
                    "يكتشف الصور بلا نص بديل ومشكلات العناوين والروابط الفارغة والتباين المنخفض.",
                    "Detecta imágenes sin texto alternativo, problemas de encabezados, enlaces vacíos y bajo contraste.")),
            [Tools.PerformanceAudit] = Set(
                Cultures("بررسی کارایی", "Performance audit", "تدقيق الأداء", "Auditoría de rendimiento"),
                Cultures(
                    "حجم استایل، کلاس‌های بلااستفاده و تصاویر بزرگ را بررسی می‌کند.",
                    "Checks stylesheet size, unused classes and large images.",
                    "يفحص حجم ورقة الأنماط والفئات غير المستخدمة والصور الكبيرة.",
                    "Revisa el tamaño de la hoja de estilos, las clases sin uso y las imágenes grandes.")),
            [Tools.AnalyticsSummary] = Set(
                Cultures("خلاصهٔ آمار", "Analytics summary", "ملخص التحليلات", "Resumen de analítica"),
                Cultures(
                    "بازدید، کلیک و پیمایش را برای یک بازهٔ زمانی با صفحه‌های پربازدید برمی‌گرداند.",
                    "Returns views, clicks and scrolls for a period with the top pages.",
                    "يعيد المشاهدات والنقرات والتمرير لفترة زمنية مع الصفحات الأكثر زيارة.",
                    "Devuelve vistas, clics y desplazamientos de un periodo con las páginas principales.")),
            [Tools.EngagementPending] = Set(
                Cultures("نظرهای در انتظار", "Pending comments", "التعليقات المعلقة", "Comentarios pendientes"),
                Cultures(
                    "نظرهای در انتظار بررسی را فهرست می‌کند.",
                    "Lists comments waiting for moderation.",
                    "يعرض التعليقات بانتظار المراجعة.",
                    "Enumera los comentarios pendientes de moderación.")),
            [Tools.PatchPageSection] = Set(
                Cultures("اصلاح بخش صفحه", "Patch page section", "تعديل قسم الصفحة", "Modificar sección"),
                Cultures(
                    "جایگزینی یک بخش را پیشنهاد می‌دهد. صفحه ذخیره نمی‌شود تا کاربر تأیید کند.",
                    "Proposes a replacement for one section. The page is not saved until the user confirms.",
                    "يقترح استبدال قسم واحد. لا تُحفظ الصفحة حتى يؤكد المستخدم.",
                    "Propone el reemplazo de una sección. La página no se guarda hasta que el usuario confirme.")),
            [Tools.InsertSection] = Set(
                Cultures("درج بخش", "Insert section", "إدراج قسم", "Insertar sección"),
                Cultures(
                    "یک بخش تازه در پیش‌نویس صفحه درج می‌کند.",
                    "Inserts a new section into a page draft.",
                    "يدرج قسمًا جديدًا في مسودة الصفحة.",
                    "Inserta una sección nueva en el borrador de una página.")),
            [Tools.SavePageDraft] = Set(
                Cultures("ذخیرهٔ پیش‌نویس صفحه", "Save page draft", "حفظ مسودة الصفحة", "Guardar borrador de página"),
                Cultures(
                    "وقتی hooshvareContext.pageId مقدار دارد همان مورد را پر می‌کند و فقط وقتی شناسه‌ای باز نیست پیش‌نویس تازه می‌سازد. محتوای موجود را جایگزین نمی‌کند. CSS داده‌شده با font-face، فونت، جهت و چپ/راست به همهٔ زبان‌ها کپی می‌شود.",
                    "Fills the open item when hooshvareContext.pageId is set, or creates a draft only when no page id is open. Does not replace content that already exists. CSS sent with it is copied to every language as authored, including font-face, font, direction, and left/right.",
                    "يملأ العنصر المفتوح عندما تكون hooshvareContext.pageId موجودة، أو ينشئ مسودة فقط عندما لا يوجد معرف مفتوح. لا يستبدل محتوى موجودًا. CSS المرسل يُنسخ إلى كل اللغات كما كُتب، بما فيه font-face والخط والاتجاه واليسار/اليمين.",
                    "Rellena el elemento abierto cuando hooshvareContext.pageId está presente, o crea un borrador solo cuando no hay un id abierto. No sustituye contenido que ya existe. El CSS enviado se copia a cada idioma tal como se escribió, incluido font-face, la fuente, la dirección y left/right.")),
            [Tools.SaveTranslationDraft] = Set(
                Cultures("ذخیرهٔ پیش‌نویس ترجمه", "Save translation draft", "حفظ مسودة الترجمة", "Guardar borrador de traducción"),
                Cultures(
                    "ترجمهٔ متن صفحه را ذخیره می‌کند. CSS و JS صفحه بازنویسی نمی‌شود. کپی استایل، font-face و جهت و چپ/راست نوشته‌شده را نگه می‌دارد.",
                    "Saves translated page text. Does not rewrite page CSS or JS. A stylesheet copy keeps the authored font-face, direction, and left/right.",
                    "يحفظ نص الصفحة المترجم. لا يعيد كتابة CSS أو JS للصفحة. نسخة ورقة الأنماط تُبقي font-face والاتجاه واليسار/اليمين كما كُتبت.",
                    "Guarda el texto traducido de la página. No reescribe el CSS ni el JS. La copia de la hoja conserva el font-face, la dirección y left/right escritos.")),
            [Tools.SeoSaveDraftMeta] = Set(
                Cultures("ذخیرهٔ متن سئو", "Save SEO text", "حفظ نص SEO", "Guardar texto SEO"),
                Cultures(
                    "عنوان و توضیح سئوی یک نسخهٔ زبانی صفحه را ذخیره می‌کند.",
                    "Saves the SEO title and description of a page language version.",
                    "يحفظ عنوان ووصف SEO لنسخة لغوية من الصفحة.",
                    "Guarda el título y la descripción SEO de una versión de idioma de la página.")),
            [Tools.EngagementDraftReply] = Set(
                Cultures("پیش‌نویس پاسخ نظر", "Draft comment reply", "مسودة رد على تعليق", "Borrador de respuesta"),
                Cultures(
                    "برای یک نظر در انتظار، پاسخ پیش‌نویس آماده می‌کند؛ چیزی ارسال نمی‌شود.",
                    "Prepares a draft reply to a pending comment; nothing is posted.",
                    "يجهز مسودة رد على تعليق معلق؛ ولا يُنشر شيء.",
                    "Prepara un borrador de respuesta a un comentario pendiente; no se publica nada.")),
            [Tools.MediaRequestUpload] = Set(
                Cultures("درخواست بارگذاری", "Request upload", "طلب رفع ملف", "Solicitar subida"),
                Cultures(
                    "کارت بارگذاری فایل را برای تأیید کاربر در گفت‌وگو نشان می‌دهد.",
                    "Shows an upload card in the chat for the user to confirm.",
                    "يعرض بطاقة رفع ملف في المحادثة ليؤكدها المستخدم.",
                    "Muestra una tarjeta de subida en el chat para que el usuario la confirme.")),
            [Tools.MediaProposeGenerate] = Set(
                Cultures("پیشنهاد تولید تصویر", "Propose image generation", "اقتراح توليد صورة", "Proponer generar imagen"),
                Cultures(
                    "تولید تصویر با هوش مصنوعی را پیشنهاد می‌دهد؛ پس از تأیید کاربر اجرا می‌شود.",
                    "Proposes generating an image with AI; runs only after the user confirms.",
                    "يقترح توليد صورة بالذكاء الاصطناعي؛ ولا ينفذ إلا بعد تأكيد المستخدم.",
                    "Propone generar una imagen con IA; solo se ejecuta tras la confirmación del usuario.")),
            [Tools.MediaPromoteAttachment] = Set(
                Cultures("انتقال پیوست به رسانه", "Save attachment to media", "حفظ المرفق في الوسائط", "Guardar adjunto en medios"),
                Cultures(
                    "انتقال پیوست گفت‌وگو به کتابخانهٔ رسانهٔ سایت را پیشنهاد می‌دهد.",
                    "Proposes saving a chat attachment into the site media library.",
                    "يقترح حفظ مرفق المحادثة في مكتبة وسائط الموقع.",
                    "Propone guardar un adjunto del chat en la biblioteca de medios del sitio.")),
            [Tools.ProposeStyleChange] = Set(
                Cultures("پیشنهاد تغییر سبک", "Propose style change", "اقتراح تغيير النمط", "Proponer cambio de estilo"),
                Cultures(
                    "سبک صفحه را برای همهٔ زبان‌ها پیشنهاد می‌دهد. نوسازی ظاهر باید ریتم، عرض و تأکید را با توکن‌های موجود عوض کند، نه فقط رنگ دوباره. کپی، font-face و فونت و جهت و چپ/راست را همان‌طور که نوشته شده نگه می‌دارد.",
                    "Proposes a page style for every language of that page. A visual refresh must change rhythm, width, and emphasis with existing tokens, not only recolor. The copy keeps authored font-face, font, direction, and left/right.",
                    "يقترح نمط الصفحة لكل لغاتها. تحديث المظهر يجب أن يغيّر الإيقاع والعرض والتأكيد بالرموز الموجودة، لا إعادة التلوين فقط. النسخة تُبقي font-face والخط والاتجاه واليسار/اليمين كما كُتبت.",
                    "Propone el estilo de la página para todos sus idiomas. Un refresco visual debe cambiar el ritmo, el ancho y el énfasis con los tokens existentes, no solo recolorear. La copia conserva el font-face, la fuente, la dirección y left/right escritos.")),
            [Tools.SaveSiteDraft] = Set(
                Cultures("پیشنهاد پیش‌نویس سایت", "Propose site draft", "اقتراح مسودة الموقع", "Proponer borrador del sitio"),
                Cultures(
                    "پیش‌نویس اول سایت (سیستم طراحی و صفحه‌های آغازین) را برای تأیید پیشنهاد می‌دهد.",
                    "Proposes a first site draft (design system and starter pages) for confirmation.",
                    "يقترح المسودة الأولى للموقع (نظام التصميم وصفحات البداية) للتأكيد.",
                    "Propone un primer borrador del sitio (sistema de diseño y páginas iniciales) para confirmar.")),
            [Tools.ProposeCssCleanup] = Set(
                Cultures("پیشنهاد پاک‌سازی استایل", "Propose CSS cleanup", "اقتراح تنظيف CSS", "Proponer limpieza de CSS"),
                Cultures(
                    "استایل پاک‌شدهٔ سایت را با نمایش تفاوت برای تأیید کاربر پیشنهاد می‌دهد.",
                    "Proposes a cleaned-up site stylesheet with a diff for the user to confirm.",
                    "يقترح ورقة أنماط منظفة للموقع مع عرض الفروق ليؤكدها المستخدم.",
                    "Propone una hoja de estilos limpia con una comparación para que el usuario la confirme.")),
            [Tools.RedirectPropose] = Set(
                Cultures("پیشنهاد تغییر مسیر", "Propose redirect", "اقتراح إعادة توجيه", "Proponer redirección"),
                Cultures(
                    "تغییر مسیر از یک نشانی قدیمی به نشانی تازه را برای تأیید پیشنهاد می‌دهد.",
                    "Proposes a redirect from an old address to a new one for confirmation.",
                    "يقترح إعادة توجيه من عنوان قديم إلى عنوان جديد للتأكيد.",
                    "Propone una redirección de una dirección antigua a una nueva para confirmar.")),
            [Tools.ImportFromUrl] = Set(
                Cultures("وارد کردن از نشانی", "Import from URL", "الاستيراد من رابط", "Importar desde URL"),
                Cultures(
                    "یک صفحه از سایت کاربر را می‌خواند و وارد کردن آن را برای تأیید پیشنهاد می‌دهد.",
                    "Reads a page of the user's site and proposes importing it for confirmation.",
                    "يقرأ صفحة من موقع المستخدم ويقترح استيرادها للتأكيد.",
                    "Lee una página del sitio del usuario y propone importarla para confirmar.")),
            [Tools.PublishPage] = Set(
                Cultures("درخواست انتشار صفحه", "Request page publish", "طلب نشر الصفحة", "Solicitar publicación"),
                Cultures(
                    "انتشار صفحه را برای بازبین می‌فرستد. صفحه تا تأیید بازبین منتشر نمی‌شود.",
                    "Asks a reviewer to publish the page. The page stays unpublished until the reviewer confirms.",
                    "يرسل طلب نشر الصفحة إلى مراجع. تبقى الصفحة غير منشورة حتى يؤكد المراجع.",
                    "Pide a un revisor que publique la página. La página sigue sin publicar hasta que el revisor confirme."))
        };

    public static CmsMcpToolSeedTextSet Get(string toolName)
    {
        return Texts.TryGetValue(toolName, out var textSet)
            ? textSet
            : throw new KeyNotFoundException($"Missing MCP seed texts for tool '{toolName}'.");
    }

    private static CmsMcpToolSeedTextSet Set(
        IReadOnlyDictionary<string, string> displayNames,
        IReadOnlyDictionary<string, string> descriptions) => new(displayNames, descriptions);

    private static IReadOnlyDictionary<string, string> Cultures(string fa, string en, string ar, string es) =>
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["fa"] = fa,
            ["en"] = en,
            ["ar"] = ar,
            ["es"] = es
        };
}

public sealed record CmsMcpToolSeedTextSet(
    IReadOnlyDictionary<string, string> DisplayNames,
    IReadOnlyDictionary<string, string> Descriptions);
