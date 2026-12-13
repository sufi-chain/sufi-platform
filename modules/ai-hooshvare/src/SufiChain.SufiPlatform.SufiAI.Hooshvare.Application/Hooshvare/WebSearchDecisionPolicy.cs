using System.Text.RegularExpressions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public record WebSearchDecision(bool Required, string Reason, string Query, string? TimeRange, string[] Urls);

public interface IWebSearchDecisionPolicy
{
    WebSearchDecision Decide(string message);
}

public class WebSearchDecisionPolicy : IWebSearchDecisionPolicy, ITransientDependency
{
    private static readonly Regex Urls = new(@"https?://[^\s<>""']+", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex Explicit = new(@"\b(browse|search (the )?(web|internet|online)|look up|check online|verify|find sources)\b|جستجو|جست‌وجو|بررسی آنلاین|ابحث|تحقق|buscar en internet|busca en la web|verifica", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex Fresh = new(@"\b(today|latest|current|recent|news|prices?|schedules?|availability|releases?|laws?|ceo|president)\b|امروز|جدیدترین|اخبار|قیمت|اليوم|أحدث|الأخبار|الأسعار|\b(hoy|últim[oa]s?|actual|noticias|precios)\b", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex Transform = new(@"^\s*(please\s+|can you\s+|could you\s+)?(translate|rewrite|write a (story|poem)|ترجمه|بازنویسی|ترجم|traduce|reescribe)\b", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex SuppliedSummary = new(@"^\s*(please\s+|can you\s+)?(summari[sz]e|خلاصه|لخص|resume)\b.*(:|\n|this text|following text|supplied text)", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex ReadUrl = new(@"\b(read|summari[sz]e|fetch|open|review|explain)\b|بخوان|خلاصه|بررسی|اقرأ|لخص|lee|resume|abre", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));

    public virtual WebSearchDecision Decide(string message)
    {
        var text = message.Length > 8000 ? message[..8000] : message;
        var urls = Urls.Matches(text).Select(m => m.Value.TrimEnd('.', ',', ')', ']', ';', '،'))
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToArray();
        if (urls.Length > 0 && (ReadUrl.IsMatch(text) || Explicit.IsMatch(text)))
            return new(true, "DirectUrl", text, null, urls);
        if (Transform.IsMatch(text) || SuppliedSummary.IsMatch(text)) return new(false, "SuppliedText", "", null, []);
        if (Regex.IsMatch(text.Trim(), @"^(what about |how about |and )?(today|latest|current|now)[?!.]*$", RegexOptions.IgnoreCase))
            return new(false, "NoResearchSubject", "", null, []);
        var explicitSearch = Explicit.IsMatch(text);
        var fresh = Fresh.IsMatch(text);
        return new(explicitSearch || fresh, explicitSearch ? "ExplicitSearch" : fresh ? "Freshness" : "Skipped", text,
            Regex.IsMatch(text, @"\b(today|hoy)\b|امروز|اليوم", RegexOptions.IgnoreCase) ? "day" : null, []);
    }
}
