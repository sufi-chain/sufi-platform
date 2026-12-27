using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Guidance;
using SufiChain.SufiPlatform.SufiWorks.Relations;
using SufiChain.SufiPlatform.SufiAI.Knowledge;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Relations;

/// <summary>Initial evidence source: exact currently published public article passages only.</summary>
[ExposeServices(typeof(IKnowledgeProposalEvidenceValidator), typeof(KBKnowledgeProposalEvidenceValidator))]
public class KBKnowledgeProposalEvidenceValidator : IKnowledgeProposalEvidenceValidator, ITransientDependency
{
    private readonly IHelpDeskKbEvidenceMcpAppService _reader;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;

    public KBKnowledgeProposalEvidenceValidator(IHelpDeskKbEvidenceMcpAppService reader, ICurrentTenant tenant, ICurrentUser user)
    {
        _reader = reader;
        _tenant = tenant;
        _user = user;
    }

    public virtual async Task<bool> IsCurrentAndAccessibleAsync(KnowledgeProposalEvidence evidence, Guid actorId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_user.IsAuthenticated || actorId == Guid.Empty || _user.Id != actorId || _tenant.Id != evidence.TenantId ||
            evidence.ScopeType != HelpDeskRelationEntityTypes.Project || evidence.EntityType != HelpDeskRelationEntityTypes.Article ||
            evidence.ScopeId == Guid.Empty || evidence.EntityId == Guid.Empty ||
            !Guid.TryParseExact(evidence.Version, "N", out var versionId) || versionId == Guid.Empty)
            return false;

        // Canonical locator: utf16:<offset>:<length>:<language>. Hash is SHA-256 of UTF-8 passage bytes.
        var locator = evidence.Locator.Split(':');
        if (locator.Length != 4 || locator[0] != "utf16" ||
            !int.TryParse(locator[1], NumberStyles.None, CultureInfo.InvariantCulture, out var offset) ||
            !int.TryParse(locator[2], NumberStyles.None, CultureInfo.InvariantCulture, out var length) ||
            length is < 2 or > 12000 || offset < 0 ||
            locator[3] is not ("en" or "fa" or "ar" or "es")) return false;

        ArticleEvidenceResultDto result;
        try
        {
            result = await _reader.GetArticleEvidenceAsync(new GetArticleEvidenceInput
            {
                ProjectId = evidence.ScopeId, ArticleId = evidence.EntityId, VersionId = versionId,
                Offset = offset, MaxCharacters = length, LanguageCode = locator[3]
            });
        }
        catch (AbpAuthorizationException) { return false; }
        catch (Volo.Abp.BusinessException) { return false; }

        cancellationToken.ThrowIfCancellationRequested();
        var citation = result.Citation;
        if (_tenant.Id != evidence.TenantId || !_user.IsAuthenticated || _user.Id != actorId ||
            result.Status != "ok" || result.Offset != offset || result.Content?.Length != length ||
            result.OffsetUnit != "utf16-code-units" || citation == null ||
            citation.ProjectId != evidence.ScopeId || citation.ArticleId != evidence.EntityId ||
            citation.VersionId != versionId || citation.LanguageCode != locator[3]) return false;
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(result.Content))).ToLowerInvariant();
        return string.Equals(digest, evidence.Sha256, StringComparison.Ordinal);
    }
}
