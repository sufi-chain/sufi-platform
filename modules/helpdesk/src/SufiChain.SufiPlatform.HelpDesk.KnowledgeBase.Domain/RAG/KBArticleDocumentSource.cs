using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using KbPublicArticleText = SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.KbPublicArticleText;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Repositories;
using SufiChain.SufiPlatform.SufiAI;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.RAG;

// ABP only auto-exposes interfaces whose name matches the class suffix; this does not.
[ExposeServices(typeof(ISufiAIDocumentSource))]
public class KBArticleDocumentSource : ISufiAIDocumentSource, ITransientDependency
{
    // Must equal HelpDeskRagSourceNames.KnowledgeBase and HooshvareRagSourceNames.HelpDeskKnowledgeBase.
    public const string Name = "HelpDesk.KnowledgeBase";

    private readonly IHelpDeskProjectRepository _helpDeskProjectRepository;
    private readonly IKBArticleRepository _articleRepository;
    private readonly KnowledgeBaseRagOptions _options;

    public KBArticleDocumentSource(
        IHelpDeskProjectRepository helpDeskProjectRepository,
        IKBArticleRepository articleRepository,
        IOptions<KnowledgeBaseRagOptions> options)
    {
        _helpDeskProjectRepository = helpDeskProjectRepository;
        _articleRepository = articleRepository;
        _options = options.Value;
    }

    public virtual string SourceName => Name;

    public virtual async Task<List<SufiAIDocumentChunk>> SearchAsync(
        string? query = null,
        int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        var projects = await GetActiveKbProjectsAsync(cancellationToken);
        var documents = new List<SufiAIDocumentChunk>();

        foreach (var project in projects)
        {
            if (documents.Count >= maxResults)
            {
                break;
            }

            var articles = await _articleRepository.GetPublishedListAsync(
                project.Id,
                includeDetails: true,
                cancellationToken: cancellationToken);

            foreach (var article in FilterArticles(articles, query).Where(CanIndexArticle))
            {
                if (article.FindPreferredTranslation() == null)
                {
                    continue;
                }

                documents.Add(ToDocumentChunk(article, project));

                if (documents.Count >= maxResults)
                {
                    break;
                }
            }
        }

        return documents;
    }

    public virtual async Task<SufiAIDocumentChunk?> GetByIdAsync(
        string documentId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(documentId, out var articleId))
        {
            return null;
        }

        var article = await _articleRepository.FindAsync(articleId, includeDetails: true, cancellationToken);
        if (article == null || !CanIndexArticle(article) || article.FindPreferredTranslation() == null)
        {
            return null;
        }

        var helpDeskProject = await _helpDeskProjectRepository.FindAsync(article.ProjectId, cancellationToken: cancellationToken);
        return helpDeskProject == null ? null : ToDocumentChunk(article, helpDeskProject);
    }

    public virtual async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
    {
        var projects = await GetActiveKbProjectsAsync(cancellationToken);
        long count = 0;

        foreach (var project in projects)
        {
            var articles = await _articleRepository.GetPublishedListAsync(
                project.Id,
                includeDetails: false,
                cancellationToken: cancellationToken);

            count += articles.Count(CanIndexArticle);
        }

        return count > int.MaxValue ? int.MaxValue : (int)count;
    }

    protected virtual async Task<List<HelpDeskProject>> GetActiveKbProjectsAsync(
        CancellationToken cancellationToken)
    {
        return await _helpDeskProjectRepository.GetActiveListAsync(cancellationToken);
    }

    protected virtual IEnumerable<KBArticle> FilterArticles(IEnumerable<KBArticle> articles, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return articles;
        }

        return articles.Where(article =>
            article.Translations.Any(translation =>
                translation.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                translation.Slug.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                translation.Content.Contains(query, StringComparison.OrdinalIgnoreCase)));
    }

    protected virtual SufiAIDocumentChunk ToDocumentChunk(KBArticle article, HelpDeskProject project)
    {
        var translation = article.GetPreferredTranslation();
        var publicUrl = BuildPublicUrl(article, project);

        return new SufiAIDocumentChunk
        {
            Id = article.Id.ToString("D"),
            SourceName = SourceName,
            SourceId = article.Id.ToString("D"),
            Content = BuildContent(translation),
            CreatedAt = article.CreationTime,
            UpdatedAt = article.LastModificationTime,
            Metadata = new Dictionary<string, object>
            {
                ["articleId"] = article.Id.ToString("D"),
                ["tenantId"] = article.TenantId?.ToString("D") ?? string.Empty,
                ["projectId"] = article.ProjectId.ToString("D"),
                ["projectName"] = project.Name,
                ["categoryId"] = article.CategoryId.ToString("D"),
                ["title"] = translation.Title,
                ["slug"] = translation.Slug,
                ["publicUrl"] = publicUrl,
                ["canonicalUrl"] = publicUrl,
                ["citationUrl"] = publicUrl,
                ["citationLabel"] = BuildCitationLabel(article, project),
                ["chunkTitle"] = translation.Title,
                ["headingHierarchy"] = ExtractHeadingHierarchy(translation.Content),
                ["languageCode"] = translation.LanguageCode,
                ["visibility"] = article.Visibility.ToString(),
                ["status"] = article.Status.ToString(),
                [HelpDeskConsts.KnowledgeBasePublicMetadataKey] = project.IsPublicKnowledgeBase() ? "true" : "false"
            }
        };
    }

    protected virtual string BuildContent(KBArticleTranslation translation)
    {
        // Readers can hide the AI-context section. The index keeps the full article.
        return NormalizeMarkdown($"# {translation.Title}\n\n{KbPublicArticleText.ForIndex(translation.Content)}");
    }

    protected virtual bool CanIndexArticle(KBArticle article)
    {
        return article.Status == ArticleStatus.Published &&
               (article.Visibility == ArticleVisibility.Public ||
                (!_options.PublicOnlyIndexing && article.Visibility == ArticleVisibility.Internal));
    }

    protected virtual string NormalizeMarkdown(string markdown)
    {
        var normalized = markdown.Replace("\r\n", "\n").Replace('\r', '\n');
        var codeBlocks = new List<string>();
        normalized = Regex.Replace(normalized, "```[\\s\\S]*?```", match =>
        {
            var token = $"@@KB_CODE_BLOCK_{codeBlocks.Count}@@";
            codeBlocks.Add(match.Value);
            return token;
        });

        normalized = Regex.Replace(normalized, @"<script\b[^>]*>.*?</script>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<style\b[^>]*>.*?</style>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<h([1-6])\b[^>]*>(.*?)</h\1>", m =>
        {
            var level = int.Parse(m.Groups[1].Value);
            return $"{new string('#', level)} {StripTags(m.Groups[2].Value).Trim()}";
        }, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        normalized = Regex.Replace(normalized, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"</p\s*>", "\n\n", RegexOptions.IgnoreCase);
        normalized = StripTags(normalized);
        normalized = Regex.Replace(normalized, @"\n{3,}", "\n\n");

        for (var i = 0; i < codeBlocks.Count; i++)
        {
            normalized = normalized.Replace($"@@KB_CODE_BLOCK_{i}@@", codeBlocks[i]);
        }

        return normalized.Trim();
    }

    protected virtual List<string> ExtractHeadingHierarchy(string markdown)
    {
        return Regex.Matches(markdown.Replace("\r\n", "\n").Replace('\r', '\n'), @"^\s{0,3}#{1,6}\s+(.+)$", RegexOptions.Multiline)
            .Select(x => x.Groups[1].Value.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();
    }

    protected virtual string BuildPublicUrl(KBArticle article, HelpDeskProject project)
    {
        var translation = article.GetPreferredTranslation();
        var path = _options.PublicArticlePathTemplate
            .Replace("{projectId}", Uri.EscapeDataString(project.Id.ToString("D")))
            .Replace("{projectName}", Uri.EscapeDataString(project.Name))
            .Replace("{languageCode}", Uri.EscapeDataString(translation.LanguageCode))
            .Replace("{slug}", Uri.EscapeDataString(translation.Slug));

        if (string.IsNullOrWhiteSpace(_options.PublicBaseUrl))
        {
            return path;
        }

        return $"{_options.PublicBaseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    protected virtual string BuildCitationLabel(KBArticle article, HelpDeskProject project)
    {
        return $"{project.Name}: {article.GetPreferredTranslation().Title}";
    }

    private static string StripTags(string value)
    {
        return Regex.Replace(value, "<.*?>", string.Empty, RegexOptions.Singleline);
    }
}
