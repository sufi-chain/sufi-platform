using System.Text.Json;
using Shouldly;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormsReleaseReviewTests
{
    [Fact]
    public void Form_key_unique_index_filters_soft_deleted_rows_on_ef_and_mongo()
    {
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore/EntityFrameworkCore/FormsDbContextModelCreatingExtensions.cs"))
            .ShouldContain(".IsUniqueForActiveRows(builder)");
        File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiForms.MongoDB/MongoDB/FormsMongoDbContextExtensions.cs"))
            .ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    [Fact]
    public void Published_schema_reads_stay_on_the_records_integration_contract()
    {
        var integration = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Application/Integration/FormDefinitionIntegrationService.cs"));
        integration.ShouldContain("entity.PublishState != FormPublishState.Published");
        integration.ShouldContain("!entity.IsActive");

        var records = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Blazor/Pages/DynamicFormRecordsPage.razor.cs"));
        records.ShouldContain("IFormDefinitionIntegrationService");
        records.ShouldNotContain("IFormDefinitionAppService");

        var crud = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Blazor.Public/Components/SufiDynamicCrudPage.razor.cs"));
        crud.ShouldContain("FormDefinitionIntegrationService.FindByKeyAsync");
        crud.ShouldNotContain("IFormDefinitionAppService");

        var describe = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Application/Mcp/FormsMcpAppService.cs"));
        describe.ShouldContain("SufiFormsErrorCodes.FormDefinitionNotPublished");
        describe.ShouldNotContain("DefinitionAppService.GetByKeyAsync");
    }

    [Fact]
    public void Job_results_and_inactive_writes_keep_their_own_guards()
    {
        var jobs = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Application/Jobs/FormDataJobAppService.cs"));
        jobs.ShouldContain("SufiFormsPermissions.Records.Import");
        jobs.ShouldContain("SufiFormsPermissions.Records.Export");
        jobs.ShouldContain("SufiFormsErrorCodes.FormDefinitionInactive");

        var manager = File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Domain/Records/FormRecordManager.cs"));
        manager.ShouldContain("SufiFormsErrorCodes.FormDefinitionInactive");
    }

    [Fact]
    public async Task An_inactive_published_form_refuses_a_new_record()
    {
        var definition = new FormDefinition(Guid.NewGuid(), null, "intake", "Intake", "Intake");
        definition.AddField(new FormField(Guid.NewGuid(), "topic", FormFieldType.Text, "Topic"));
        definition.Publish(incrementVersion: false);
        definition.SetActive(false);

        var error = await Should.ThrowAsync<BusinessException>(() =>
            new FormRecordManager().CreateAsync(definition, new Dictionary<string, object?> { ["topic"] = "hello" }));
        error.Code.ShouldBe(SufiFormsErrorCodes.FormDefinitionInactive);
    }

    [Fact]
    public void Error_codes_and_spanish_labels_are_present_in_every_culture()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es" })
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Find(
                "SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/" + culture + ".json")));
            var texts = document.RootElement.GetProperty("texts");
            texts.TryGetProperty("SufiForms:FormDefinitionPageKeyConflict", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiForms:FormBranchRuleInvalid", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiForms:FormDataJobResultNotFound", out _).ShouldBeTrue();
            texts.TryGetProperty("SufiForms:MaxFormsReached", out _).ShouldBeTrue();
        }

        using var spanish = JsonDocument.Parse(File.ReadAllText(Find(
            "SufiChain.SufiPlatform.SufiForms.Domain.Shared/Localization/SufiForms/es.json")));
        var es = spanish.RootElement.GetProperty("texts");
        es.GetProperty("Forms.Archive").GetString().ShouldBe("Archivar");
        es.GetProperty("Forms.Submit").GetString().ShouldBe("Enviar");
        es.GetProperty("Forms.FieldType.Checkbox").GetString().ShouldBe("Casilla");
        es.GetProperty("Jobs.JobType").GetString().ShouldBe("Tipo de trabajo");
    }

    [Fact]
    public void Fody_weavers_disable_captured_context()
    {
        foreach (var relative in new[]
        {
            "SufiChain.SufiPlatform.SufiForms.Domain.Shared/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Domain/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Application.Contracts/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Application/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.EntityFrameworkCore/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.MongoDB/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.HttpApi/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.HttpApi.Client/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Blazor/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Blazor.Public/FodyWeavers.xml",
            "SufiChain.SufiPlatform.SufiForms.Blazor.Server/FodyWeavers.xml"
        })
        {
            File.ReadAllText(Find(relative))
                .ShouldContain("ContinueOnCapturedContext=\"false\"");
        }
    }

    private static string Find(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(dir.FullName, "modules/forms/src", relative);
            if (File.Exists(path))
            {
                return path;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relative);
    }
}
