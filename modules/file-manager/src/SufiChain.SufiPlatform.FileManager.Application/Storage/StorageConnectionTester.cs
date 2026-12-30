using Amazon;
using Amazon.S3;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Minio;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.Localization;
using System;
using System.IO;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.FileManager.Storage;

public class StorageConnectionTester : ITransientDependency
{
    public ILogger<StorageConnectionTester> Logger { get; set; } = NullLogger<StorageConnectionTester>.Instance;

    private readonly IStringLocalizer<SufiFileManagerResource> _localizer;
    private readonly IStorageDatabaseConnectionProbe? _databaseProbe;

    public StorageConnectionTester(
        IStringLocalizer<SufiFileManagerResource> localizer,
        IStorageDatabaseConnectionProbe? databaseProbe = null)
    {
        _localizer = localizer;
        _databaseProbe = databaseProbe;
    }

    public virtual async Task<TestStorageConnectionResult> TestAsync(TestStorageConnectionInput input)
    {
        return input.StorageProvider switch
        {
            FileStructureStorageProvider.Database => await TestDatabaseAsync(input),
            FileStructureStorageProvider.FileSystem => await TestFileSystemAsync(input),
            FileStructureStorageProvider.MinIO => await TestMinioAsync(input),
            FileStructureStorageProvider.S3Provider => await TestS3Async(input),
            _ => Fail("StorageUnknownProvider")
        };
    }

    private async Task<TestStorageConnectionResult> TestDatabaseAsync(TestStorageConnectionInput input)
    {
        var connStr = input.DatabaseConnectionString;
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return Fail("StorageConnectionStringRequired");
        }

        try
        {
            if (_databaseProbe != null)
            {
                await _databaseProbe.ProbeAsync(connStr);
            }
            else
            {
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync();
                await conn.CloseAsync();
            }

            return Success("StorageConnectionSuccessful");
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Storage connection test failed.");
            return Fail("StorageConnectionFailed");
        }
    }

    private Task<TestStorageConnectionResult> TestFileSystemAsync(TestStorageConnectionInput input)
    {
        var basePath = input.FileSystemBasePath;
        if (string.IsNullOrWhiteSpace(basePath))
        {
            return Task.FromResult(Fail("StorageBasePathRequired"));
        }

        try
        {
            var fullPath = Path.GetFullPath(basePath);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }

            var testFile = Path.Combine(fullPath, ".connection-test-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(testFile, "test");
            File.Delete(testFile);

            return Task.FromResult(Success("StoragePathAccessible"));
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Storage connection test failed.");
            return Task.FromResult(Fail("StorageConnectionFailed"));
        }
    }

    private async Task<TestStorageConnectionResult> TestMinioAsync(TestStorageConnectionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.MinioEndPoint) || string.IsNullOrWhiteSpace(input.MinioAccessKey)
            || string.IsNullOrWhiteSpace(input.MinioSecretKey))
        {
            return Fail("StorageMinioCredentialsRequired");
        }

        try
        {
            var client = new MinioClient()
                .WithEndpoint(input.MinioEndPoint.TrimEnd('/'))
                .WithCredentials(input.MinioAccessKey, input.MinioSecretKey)
                .Build();

            await client.ListBucketsAsync();
            return Success("StorageConnectionSuccessful");
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Storage connection test failed.");
            return Fail("StorageConnectionFailed");
        }
    }

    private async Task<TestStorageConnectionResult> TestS3Async(TestStorageConnectionInput input)
    {
        if (string.IsNullOrWhiteSpace(input.S3AccessKeyId) || string.IsNullOrWhiteSpace(input.S3SecretAccessKey))
        {
            return Fail("StorageS3CredentialsRequired");
        }

        try
        {
            AmazonS3Config config;
            var region = string.IsNullOrWhiteSpace(input.S3Region) ? "us-east-1" : input.S3Region;

            if (!string.IsNullOrWhiteSpace(input.S3EndPoint))
            {
                config = new AmazonS3Config
                {
                    ServiceURL = input.S3EndPoint.TrimEnd('/'),
                    ForcePathStyle = true,
                    AuthenticationRegion = region
                };
            }
            else
            {
                config = new AmazonS3Config { RegionEndpoint = RegionEndpoint.GetBySystemName(region) };
            }

            using var client = new AmazonS3Client(input.S3AccessKeyId, input.S3SecretAccessKey, config);
            await client.ListBucketsAsync();
            return Success("StorageConnectionSuccessful");
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Storage connection test failed.");
            return Fail("StorageConnectionFailed");
        }
    }

    private TestStorageConnectionResult Success(string key) =>
        new() { Success = true, Message = _localizer[key].Value };

    private TestStorageConnectionResult Fail(string key) =>
        new() { Success = false, Message = _localizer[key].Value };
}
