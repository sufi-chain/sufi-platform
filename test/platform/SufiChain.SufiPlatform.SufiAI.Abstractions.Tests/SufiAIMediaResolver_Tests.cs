using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.FileManager;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI;

public class SufiAIMediaResolver_Tests
{
    private readonly IFileStorageIntegrationService _storage =
        Substitute.For<IFileStorageIntegrationService>();

    [Fact]
    public async Task Should_resolve_host_session_image_when_tenant_is_null()
    {
        var fileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var bytes = new byte[] { 9, 8, 7 };
        ArrangeFile(fileId, tenantId: null, sessionId, "image/jpeg", bytes);

        var result = await new SufiAIMediaResolver(_storage).ResolveAsync(
            new[] { fileId },
            new SufiAIMediaResolutionContext { SessionId = sessionId });

        result.Count.ShouldBe(1);
        result[0].Kind.ShouldBe(SufiAIMediaKind.Image);
        result[0].Bytes.ShouldBe(bytes);
    }

    [Fact]
    public async Task Should_reject_tenant_file_when_context_tenant_is_null()
    {
        var fileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        ArrangeMetadata(fileId, Guid.NewGuid(), sessionId, "image/png");

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new SufiAIMediaResolver(_storage).ResolveAsync(
                new[] { fileId },
                new SufiAIMediaResolutionContext { SessionId = sessionId }));

        exception.Code.ShouldBe(SufiAIMediaErrorCodes.Unauthorized);
        await _storage.DidNotReceive().GetContentAsync(fileId);
    }

    [Fact]
    public async Task Should_reject_host_file_when_context_has_tenant()
    {
        var fileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        ArrangeMetadata(fileId, tenantId: null, sessionId, "image/png");

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new SufiAIMediaResolver(_storage).ResolveAsync(
                new[] { fileId },
                new SufiAIMediaResolutionContext
                {
                    TenantId = Guid.NewGuid(),
                    SessionId = sessionId
                }));

        exception.Code.ShouldBe(SufiAIMediaErrorCodes.Unauthorized);
        await _storage.DidNotReceive().GetContentAsync(fileId);
    }

    [Fact]
    public async Task Should_keep_operator_gallery_bound_to_the_same_tenant()
    {
        var fileId = Guid.NewGuid();
        ArrangeMetadata(fileId, Guid.NewGuid(), sessionId: Guid.NewGuid(), "image/png", entityType: "Gallery");

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new SufiAIMediaResolver(_storage).ResolveAsync(
                new[] { fileId },
                new SufiAIMediaResolutionContext
                {
                    TenantId = Guid.NewGuid(),
                    AllowOperatorGallery = true
                }));

        exception.Code.ShouldBe(SufiAIMediaErrorCodes.Unauthorized);
        await _storage.DidNotReceive().GetContentAsync(fileId);
    }

    [Fact]
    public async Task Should_allow_operator_gallery_file_in_the_same_tenant()
    {
        var fileId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var bytes = new byte[] { 4, 5 };
        ArrangeFile(fileId, tenantId, sessionId: Guid.NewGuid(), "application/pdf", bytes, entityType: "Gallery");

        var result = await new SufiAIMediaResolver(_storage).ResolveAsync(
            new[] { fileId },
            new SufiAIMediaResolutionContext
            {
                TenantId = tenantId,
                AllowOperatorGallery = true
            });

        result.Count.ShouldBe(1);
        result[0].Kind.ShouldBe(SufiAIMediaKind.Pdf);
    }

    [Fact]
    public async Task Should_reject_missing_mime_type_without_reading_content()
    {
        var fileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        ArrangeMetadata(fileId, tenantId: null, sessionId, mimeType: null!);

        var exception = await Should.ThrowAsync<BusinessException>(() =>
            new SufiAIMediaResolver(_storage).ResolveAsync(
                new[] { fileId },
                new SufiAIMediaResolutionContext { SessionId = sessionId }));

        exception.Code.ShouldBe(SufiAIMediaErrorCodes.Unsupported);
        await _storage.DidNotReceive().GetContentAsync(fileId);
    }

    private void ArrangeMetadata(
        Guid fileId,
        Guid? tenantId,
        Guid sessionId,
        string mimeType,
        string entityType = "Chat.Session")
    {
        _storage.GetAsync(fileId).Returns(new FileReferenceDto
        {
            Id = fileId,
            TenantId = tenantId,
            MimeType = mimeType,
            FileName = "file.bin",
            SizeInBytes = 3,
            EntityType = entityType,
            EntityId = sessionId
        });
    }

    private void ArrangeFile(
        Guid fileId,
        Guid? tenantId,
        Guid sessionId,
        string mimeType,
        byte[] bytes,
        string entityType = "Chat.Session")
    {
        ArrangeMetadata(fileId, tenantId, sessionId, mimeType, entityType);
        _storage.GetContentAsync(fileId).Returns(new FileContentBytesDto
        {
            Id = fileId,
            MimeType = mimeType,
            Content = bytes
        });
    }
}
