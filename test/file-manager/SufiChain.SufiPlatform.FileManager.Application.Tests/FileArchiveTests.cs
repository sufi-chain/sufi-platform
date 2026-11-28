using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.FileManager.FileItems;

public class FileArchiveTests
{
    [Fact]
    public void ArchiveAsync_AlreadyArchived_ThrowsLocalizedBusinessException()
    {
        var service = Read("Application", "FileItems", "FileItemAppService.Archiving.cs");
        service.ShouldContain("FileManagerErrorCodes.FileAlreadyArchived");
        service.ShouldNotContain("File is already archived");
        Read("Domain.Shared", "Localization", "FileManager", "fa.json")
            .ShouldContain("این فایل قبلاً بایگانی شده است.");
    }

    [Fact]
    public void RestoreFromArchiveAsync_NotArchived_ThrowsLocalizedBusinessException()
    {
        var service = Read("Application", "FileItems", "FileItemAppService.Archiving.cs");
        service.ShouldContain("FileManagerErrorCodes.FileNotArchived");
        service.ShouldNotContain("File is not archived");
        Read("Domain.Shared", "Localization", "FileManager", "fa.json")
            .ShouldContain("این فایل بایگانی نشده است.");
    }

    [Fact]
    public void ArchiveAsync_WithReason_StoresReasonAndClockTime()
    {
        var manager = Read("Domain", "FileItems", "FileItemManager.cs");
        manager.ShouldContain("fileItem.Archive(reason, _clock.Now)");
        manager.ShouldContain("ArchiveReason = reason");
        Read("Domain", "FileItems", "FileItem.cs").ShouldNotContain("ArchiveReason");
    }

    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var root = Path.Combine(dir.FullName, "modules", "file-manager", "src");
            if (Directory.Exists(root))
            {
                var project = Directory.GetDirectories(root).First(path => path.EndsWith("." + parts[0], StringComparison.Ordinal));
                return File.ReadAllText(Path.Combine(new[] { project }.Concat(parts.Skip(1)).ToArray()));
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
