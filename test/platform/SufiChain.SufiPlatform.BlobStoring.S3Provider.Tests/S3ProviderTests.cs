using System.Net;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.BlobStoring.S3Provider;
using Volo.Abp.BlobStoring;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.BlobStoring.S3Provider.Tests;

public class S3ProviderTests
{
    [Fact]
    public void Temporary_credentials_cache_key_is_stable_across_configuration_wrappers()
    {
        var container = new BlobContainerConfiguration();
        container.UseS3(_ => { });

        var first = container.GetS3Configuration().TemporaryCredentialsCacheKey;
        var second = container.GetS3Configuration().TemporaryCredentialsCacheKey;

        first.ShouldNotBeNullOrWhiteSpace();
        second.ShouldBe(first);
    }

    [Fact]
    public void UseS3_selects_the_s3_provider_and_naming_normalizer()
    {
        var container = new BlobContainerConfiguration();
        container.UseS3(s3 => s3.Region = "us-east-1");

        container.ProviderType.ShouldBe(typeof(S3BlobProvider));
        container.NamingNormalizers.ShouldContain(typeof(S3BlobNamingNormalizer));
    }

    [Theory]
    [InlineData("My.Bucket_Name", "my.bucketname")]
    [InlineData("ab", "ab0")]
    [InlineData("192.168.5.4", "000")]
    public void Naming_normalizer_enforces_s3_bucket_rules(string input, string expected)
    {
        new S3BlobNamingNormalizer().NormalizeContainerName(input).ShouldBe(expected);
    }

    [Fact]
    public void Blob_name_calculator_prefixes_host_and_tenant_paths()
    {
        var configuration = new BlobContainerConfiguration();
        var args = new BlobProviderExistsArgs("files", configuration, "2026/02/file.png");
        var hostTenant = Substitute.For<ICurrentTenant>();
        hostTenant.Id.Returns((Guid?)null);

        new DefaultS3BlobNameCalculator(hostTenant).Calculate(args).ShouldBe("host/2026/02/file.png");

        var tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);

        new DefaultS3BlobNameCalculator(tenant).Calculate(args)
            .ShouldBe($"tenants/{tenantId:D}/2026/02/file.png");
    }

    [Fact]
    public void Public_url_builder_uses_configured_base_or_derives_from_endpoint_and_region()
    {
        S3PublicUrlBuilder.ResolvePublicBaseUrl("https://cdn.example/", null, "eu-west-1", "bucket", true)
            .ShouldBe("https://cdn.example");
        S3PublicUrlBuilder.ResolvePublicBaseUrl(null, "https://minio.example:9000/", "us-east-1", "bucket", true)
            .ShouldBe("https://minio.example:9000/bucket");
        S3PublicUrlBuilder.ResolvePublicBaseUrl(null, null, null, "bucket", true)
            .ShouldBe("https://bucket.s3.us-east-1.amazonaws.com");
        S3PublicUrlBuilder.ResolvePublicBaseUrl("https://cdn.example", null, null, "bucket", false)
            .ShouldBeNull();

        var tenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        S3PublicUrlBuilder.BuildObjectUrl("https://cdn.example/", "docs/a.pdf", tenantId)
            .ShouldBe($"https://cdn.example/tenants/{tenantId:D}/docs/a.pdf");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "AccessDenied", true)]
    [InlineData(HttpStatusCode.Forbidden, "NoSuchKey", true)]
    [InlineData(HttpStatusCode.Forbidden, "AccessDenied", false)]
    [InlineData(HttpStatusCode.InternalServerError, "InternalError", false)]
    public void Missing_object_detection_ignores_non_not_found_s3_errors(
        HttpStatusCode statusCode,
        string errorCode,
        bool expected)
    {
        S3BlobExistence.IsMissingObject(statusCode, errorCode).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 900)]
    [InlineData(899, 900)]
    [InlineData(3600, 3600)]
    [InlineData(200000, 129600)]
    public void Temporary_credential_duration_is_clamped_to_the_sts_range(int input, int expected)
    {
        DefaultAmazonS3ClientFactory.ResolveTemporaryCredentialDurationSeconds(input).ShouldBe(expected);
    }

    [Fact]
    public async Task Presigned_urls_are_skipped_for_public_or_non_s3_containers()
    {
        var configurationProvider = Substitute.For<IBlobContainerConfigurationProvider>();
        var clientFactory = Substitute.For<IAmazonS3ClientFactory>();
        var naming = Substitute.For<IBlobNormalizeNamingService>();
        var provider = new S3PresignedUrlProvider(configurationProvider, clientFactory, naming);

        var publicContainer = new BlobContainerConfiguration();
        publicContainer.UseS3(s3 =>
        {
            s3.Region = "us-east-1";
            s3.IsPublicAccess = true;
        });
        configurationProvider.Get("public").Returns(publicContainer);

        (await provider.GetPresignedDownloadUrlAsync("public", "file.png", null, TimeSpan.FromMinutes(5)))
            .ShouldBeNull();

        var otherContainer = new BlobContainerConfiguration();
        configurationProvider.Get("other").Returns(otherContainer);

        (await provider.GetPresignedDownloadUrlAsync("other", "file.png", null, TimeSpan.FromMinutes(5)))
            .ShouldBeNull();

        await clientFactory.DidNotReceiveWithAnyArgs().GetAmazonS3ClientAsync(default!);
    }

    [Fact]
    public void S3_module_depends_on_blob_storing_caching_and_security()
    {
        var dependsOn = typeof(SufiBlobStoringS3ProviderModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), inherit: false)
            .Cast<DependsOnAttribute>()
            .SelectMany(attribute => attribute.DependedTypes);

        dependsOn.ShouldContain(typeof(Volo.Abp.BlobStoring.AbpBlobStoringModule));
        dependsOn.ShouldContain(typeof(Volo.Abp.Caching.AbpCachingModule));
        dependsOn.ShouldContain(typeof(Volo.Abp.Security.AbpSecurityModule));
    }
}
