using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.FileManager;
using SufiChain.SufiPlatform.FileManager.ETOs;
using Volo.Abp;
using Volo.Abp.EventBus;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.Abstractions.Tests;

public class FileManagerContractTests
{
    [Fact]
    public void Integration_storage_contract_is_marked_as_an_integration_service()
    {
        typeof(IFileStorageIntegrationService)
            .GetCustomAttribute<IntegrationServiceAttribute>()
            .ShouldNotBeNull();
        typeof(IFileStorageTrustedService)
            .GetCustomAttribute<IntegrationServiceAttribute>()
            .ShouldBeNull();
    }

    [Theory]
    [InlineData(typeof(FileUploadedEto), "SufiChain.SufiPlatform.FileManager.FileUploaded")]
    [InlineData(typeof(FileDeletedEto), "SufiChain.SufiPlatform.FileManager.FileDeleted")]
    [InlineData(typeof(FileAccessGrantedEto), "SufiChain.SufiPlatform.FileManager.FileAccessGranted")]
    public void File_etos_keep_stable_event_names_and_the_shared_envelope(Type etoType, string eventName)
    {
        etoType.IsSubclassOf(typeof(SufiIntegrationEto)).ShouldBeTrue();
        etoType.GetCustomAttribute<EventNameAttribute>().ShouldNotBeNull().Name.ShouldBe(eventName);
    }

    [Fact]
    public void Upload_request_requires_name_content_and_mime_type()
    {
        var request = new FileUploadRequest();
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true)
            .ShouldBeFalse();
        results.SelectMany(result => result.MemberNames).ShouldContain(nameof(FileUploadRequest.FileName));
        results.SelectMany(result => result.MemberNames).ShouldContain(nameof(FileUploadRequest.MimeType));
    }

    [Fact]
    public void Folder_ensure_request_requires_structure_and_path()
    {
        var request = new FileFolderEnsureRequest();
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true)
            .ShouldBeFalse();
        results.SelectMany(result => result.MemberNames).ShouldContain(nameof(FileFolderEnsureRequest.StructureKey));
        results.SelectMany(result => result.MemberNames).ShouldContain(nameof(FileFolderEnsureRequest.Path));
    }

    [Fact]
    public void File_reference_defaults_keep_an_empty_property_bag()
    {
        var dto = new FileReferenceDto();

        dto.FileName.ShouldBe(string.Empty);
        dto.MimeType.ShouldBe(string.Empty);
        dto.Properties.ShouldNotBeNull();
        dto.Properties.ShouldBeEmpty();
        dto.TenantId.ShouldBeNull();
    }
}
