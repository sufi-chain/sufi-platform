using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class CmsEditorTipTests
{
    private const string Home = """
        <h1>به وب‌سایت تازه‌تان خوش آمدید</h1>
        <p class="cms-hero__lead">این متن را مستقیم در پیش‌نمایش ویرایش کنید، یا از سایت‌ساز بخواهید صفحه را برای کسب‌وکار شما شکل دهد.</p>
        <aside class="cms-hero__panel">
          <p class="cms-kicker">در ویرایشگر</p>
          <ol class="cms-steps">
            <li>روی هر جمله کلیک کنید و آن را بازنویسی کنید.</li>
            <li>یک بخش از کتابخانه اضافه کنید.</li>
          </ol>
        </aside>
        <p>Open today.</p>
        <p data-cms-editor-hint>Placeholder for the editor</p>
        <input type="search" placeholder="Search…" />
        """;

    [Fact]
    public void Visitors_do_not_see_editor_tips_or_placeholder_instructions()
    {
        var html = CmsEditorTips.HideFromVisitors(Home);
        html.ShouldContain("به وب‌سایت تازه‌تان خوش آمدید");
        html.ShouldContain("Open today.");
        html.ShouldContain("placeholder=\"Search…\"");
        html.ShouldNotContain("در ویرایشگر");
        html.ShouldNotContain("پیش‌نمایش");
        html.ShouldNotContain("Placeholder for the editor");
        html.ShouldNotContain("بازنویسی");
    }

    [Fact]
    public void Preview_keeps_editor_tips()
    {
        var html = CmsEditorTips.ForVisitor(Home, editorPreview: true);
        html.ShouldContain("در ویرایشگر");
        html.ShouldContain("پیش‌نمایش");
        html.ShouldContain("Placeholder for the editor");
    }
}
