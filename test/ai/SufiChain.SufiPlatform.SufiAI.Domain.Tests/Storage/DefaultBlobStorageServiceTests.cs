using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using SufiChain.SufiPlatform.SufiAI.Storage;
using Volo.Abp.BlobStoring;
using Xunit;

namespace SufiChain.SufiPlatform.SufiAI.Domain.Tests.Storage;

public class DefaultBlobStorageServiceTests
{
    [Fact]
    public async Task Fallback_storage_round_trips_and_deletes_by_file_id()
    {
        var blobs = new DictionaryBlobContainer();
        var service = new DefaultBlobStorageService(blobs, NullLogger<DefaultBlobStorageService>.Instance);
        var payload = new byte[] { 1, 2, 3, 4 };

        var uploaded = await service.UploadFileAsync(payload, "note.txt", "text/plain", "default", "chat");

        uploaded.BlobPath.ShouldBe(uploaded.FileId.ToString("N"));
        (await service.GetFileContentAsync(uploaded.FileId)).ShouldBe(payload);

        await service.DeleteFileAsync(uploaded.FileId);
        var missing = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => service.GetFileContentAsync(uploaded.FileId));
        missing.Code.ShouldBe(AIErrorCodes.FileNotFound);
    }

    private sealed class DictionaryBlobContainer : IBlobContainer
    {
        private readonly Dictionary<string, byte[]> _store = new(StringComparer.Ordinal);

        public Task SaveAsync(string name, Stream stream, bool overrideExisting = false, CancellationToken cancellationToken = default)
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            _store[name] = memory.ToArray();
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_store.Remove(name));
        }

        public Task<bool> ExistsAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_store.ContainsKey(name));
        }

        public Task<Stream> GetAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Stream>(new MemoryStream(_store[name], writable: false));
        }

        public Task<Stream?> GetOrNullAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Stream?>(_store.TryGetValue(name, out var bytes)
                ? new MemoryStream(bytes, writable: false)
                : null);
        }
    }
}
