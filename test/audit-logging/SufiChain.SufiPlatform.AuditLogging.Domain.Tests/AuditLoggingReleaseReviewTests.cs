using System.Text.Json;
using Shouldly;
using Volo.Abp.Auditing;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.AuditLogging;

public class AuditLoggingReleaseReviewTests
{
    [Fact]
    public void Entity_id_truncates_to_the_entity_id_limit()
    {
        var originalIdLimit = EntityChangeConsts.MaxEntityIdLength;
        var originalTypeLimit = EntityChangeConsts.MaxEntityTypeFullNameLength;
        EntityChangeConsts.MaxEntityIdLength = 8;
        EntityChangeConsts.MaxEntityTypeFullNameLength = 128;
        try
        {
            var change = new EntityChange(
                new SequentialGuidGenerator(),
                Guid.NewGuid(),
                new EntityChangeInfo
                {
                    ChangeTime = DateTime.UtcNow,
                    ChangeType = EntityChangeType.Updated,
                    EntityId = "1234567890",
                    EntityTypeFullName = "SufiChain.SufiPlatform.AuditLogging.AuditLog"
                });

            change.EntityId.ShouldBe("12345678");
        }
        finally
        {
            EntityChangeConsts.MaxEntityIdLength = originalIdLimit;
            EntityChangeConsts.MaxEntityTypeFullNameLength = originalTypeLimit;
        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("fa")]
    [InlineData("ar")]
    [InlineData("es")]
    public void Release_review_keys_exist(string culture)
    {
        var json = File.ReadAllText(Find($"Localization/AuditLogging/{culture}.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("texts");
        foreach (var key in new[]
        {
            "ClientId",
            "ClientName",
            "HttpMethodGet",
            "HttpMethodPut",
            "DurationMs",
            "EntityChangeType:Created",
            "EntityChangeType:Updated",
            "EntityChangeType:Deleted"
        })
        {
            texts.TryGetProperty(key, out _).ShouldBeTrue(key);
        }
    }

    [Fact]
    public void Persian_client_labels_are_not_user_labels()
    {
        var json = File.ReadAllText(Find("Localization/AuditLogging/fa.json"));
        using var document = JsonDocument.Parse(json);
        var texts = document.RootElement.GetProperty("texts");
        texts.GetProperty("ClientId").GetString().ShouldBe("شناسه کلاینت");
        texts.GetProperty("ClientName").GetString().ShouldBe("نام کلاینت");
        texts.GetProperty("ClientIpAddress").GetString().ShouldBe("آدرس IP کلاینت");
    }

    [Fact]
    public void Mongo_entity_change_list_filters_by_audit_log_id()
    {
        var source = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.MongoDB/MongoAuditLogRepository.cs",
            "modules/audit-logging/src"));
        source.ShouldContain("e.AuditLogId == auditLogId");
        source.ShouldNotContain("e.Id == auditLogId");
        source.ShouldContain("FirstOrDefaultAsync");
    }

    [Fact]
    public void Solution_lists_current_audit_logging_projects()
    {
        var slnx = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.slnx",
            "modules/audit-logging"));
        slnx.ShouldContain("SufiChain.SufiPlatform.AuditLogging.Blazor");
        slnx.ShouldContain("SufiChain.SufiPlatform.AuditLogging.Domain.Tests");
        slnx.ShouldNotContain("SufiChain.SufiAbp.AuditLogging");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.AuditLogging.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.AuditLogging.MongoDB/FodyWeavers.xml"
        })
        {
            var xml = File.ReadAllText(Find(relative, "modules/audit-logging/src"));
            xml.ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    [Fact]
    public void Detail_modal_localizes_duration_and_change_type()
    {
        var razor = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.Blazor/Components/AuditLogDetailModal.razor",
            "modules/audit-logging/src"));
        var code = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.Blazor/Components/AuditLogDetailModal.razor.cs",
            "modules/audit-logging/src"));
        razor.ShouldContain("L[\"DurationMs\"");
        razor.ShouldNotContain("ExecutionDuration ms");
        razor.ShouldContain("GetChangeTypeLabel(entityChange.ChangeType)");
        code.ShouldContain("EntityChangeType:Created");
    }

    [Fact]
    public void Audit_page_sends_utc_bounds_to_the_investigator()
    {
        var razor = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.Blazor/Pages/AuditLogs.razor",
            "modules/audit-logging/src"));
        var code = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.AuditLogging.Blazor/Pages/AuditLogs.razor.cs",
            "modules/audit-logging/src"));
        razor.ShouldContain("L[\"DurationMs\"");
        razor.ShouldContain("HttpMethodGet");
        razor.ShouldContain("HttpMethodPut");
        code.ShouldContain("WallStartToUtc");
        code.ShouldContain("WallEndToUtc");
        code.ShouldNotContain("ToString(\"yyyy-MM-dd\")");
    }

    private static string Find(string relative, string anchor = "modules/audit-logging/src/SufiChain.SufiPlatform.AuditLogging.Domain.Shared")
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, anchor, relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }

    private sealed class SequentialGuidGenerator : IGuidGenerator
    {
        public Guid Create() => Guid.NewGuid();
    }
}
