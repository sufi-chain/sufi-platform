using Shouldly;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Jobs;
using SufiChain.SufiPlatform.SufiForms.Mapping;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormRecordExportScopeTests
{
    [Fact]
    public void Empty_snapshot_exports_every_record_and_the_job_carries_the_tenant()
    {
        FormRecordExportScope.HasFilters(null).ShouldBeFalse();
        FormRecordExportScope.HasFilters("").ShouldBeFalse();
        FormRecordExportScope.HasFilters("{}").ShouldBeFalse();
        FormRecordExportScope.HasFilters("{\"filters\":[]}").ShouldBeFalse();
        FormRecordExportScope.HasFilters("{\"filters\":[{\"field\":\"city\",\"op\":\"eq\",\"value\":\"Shiraz\"}]}").ShouldBeTrue();

        typeof(IMultiTenant).IsAssignableFrom(typeof(FormRecordExportJobArgs)).ShouldBeTrue();
        typeof(IMultiTenant).IsAssignableFrom(typeof(FormRecordImportJobArgs)).ShouldBeTrue();
        var tenantId = Guid.NewGuid();
        IMultiTenant exportArgs = new FormRecordExportJobArgs { TenantId = tenantId };
        exportArgs.TenantId.ShouldBe(tenantId);
        IMultiTenant importArgs = new FormRecordImportJobArgs { TenantId = tenantId };
        importArgs.TenantId.ShouldBe(tenantId);
    }

    [Fact]
    public void Job_history_keeps_the_creation_time()
    {
        var created = new DateTime(2026, 12, 14, 9, 30, 0, DateTimeKind.Utc);
        var job = new FormDataJob(Guid.NewGuid(), Guid.NewGuid(), FormDataJobType.Export, Guid.NewGuid(), "contact", Guid.NewGuid())
        {
            CreationTime = created
        };

        var dto = new FormDataJobToDtoMapper().Map(job);

        dto.CreationTime.ShouldBe(created);
        dto.FormKey.ShouldBe("contact");
    }
}
