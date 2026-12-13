using System.Reflection;
using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.Engagement;
using SufiChain.SufiPlatform.SufiCMS.Seo;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class PublicAnonymousAuditTests
{
    [Fact]
    public void Anonymous_cms_responses_omit_audit_and_user_ids()
    {
        var creatorId = Guid.NewGuid();
        var modifierId = Guid.NewGuid();
        var deleterId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        var comment = new PublicCommentDto
        {
            Id = Guid.NewGuid(),
            AuthorName = "Visitor",
            Body = "thanks",
            CreationTime = DateTime.UtcNow
        };
        var redirect = new PublicRedirectRuleDto
        {
            FromPath = "/old",
            ToPath = "/new",
            Type = RedirectType.Permanent
        };
        var summary = new EngagementSummaryDto
        {
            IsEnabled = true,
            PageId = Guid.NewGuid(),
            Comments = [comment]
        };

        AssertNoAuditIdentity(Serialize(summary), typeof(PublicCommentDto), creatorId, modifierId, deleterId, authorId, tenantId);
        AssertNoAuditIdentity(Serialize(redirect), typeof(PublicRedirectRuleDto), creatorId, modifierId, deleterId, authorId, tenantId);
        typeof(PublicCommentDto).GetProperty("AuthorUserId").ShouldBeNull();

        ReturnType(typeof(IPublicEngagementAppService), nameof(IPublicEngagementAppService.GetSummaryAsync))
            .ShouldBe(typeof(EngagementSummaryDto));
        ReturnType(typeof(IPublicEngagementAppService), nameof(IPublicEngagementAppService.AddCommentAsync))
            .ShouldBe(typeof(PublicCommentDto));
        ReturnType(typeof(IPublicSeoAppService), nameof(IPublicSeoAppService.FindRedirectAsync))
            .ShouldBe(typeof(PublicRedirectRuleDto));
        EngagementSummaryDtoComments().ShouldBe(typeof(PublicCommentDto));
    }

    private static Type EngagementSummaryDtoComments()
    {
        return typeof(EngagementSummaryDto).GetProperty(nameof(EngagementSummaryDto.Comments))!.PropertyType.GetGenericArguments()[0];
    }

    private static Type ReturnType(Type service, string methodName)
    {
        var method = service.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        method.ShouldNotBeNull();
        return method.ReturnType.GetGenericArguments()[0];
    }

    private static string Serialize(object value)
    {
        return JsonSerializer.Serialize(value, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private static void AssertNoAuditIdentity(string json, Type dtoType, params Guid[] hiddenIds)
    {
        foreach (var name in new[] { "CreatorId", "LastModifierId", "DeleterId", "IsDeleted", "DeletionTime", "TenantId" })
        {
            dtoType.GetProperty(name).ShouldBeNull();
            json.ShouldNotContain($"\"{JsonNamingPolicy.CamelCase.ConvertName(name)}\"");
        }

        foreach (var id in hiddenIds)
        {
            json.ShouldNotContain(id.ToString());
        }
    }
}
