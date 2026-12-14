#nullable enable
using System;
using System.IO;

namespace SufiChain.SufiPlatform.Testing;

internal static class SourceTree
{
    public static string PlatformRoot => ResolvePlatformRoot();

    public static string? ChainRoot => ResolveChainRoot();

    public static string PlatformPath(string relative)
    {
        var normalized = relative.Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(PlatformRoot, normalized);
    }

    public static string ReadPlatform(string relative)
    {
        var path = PlatformPath(relative);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(path);
        }

        return File.ReadAllText(path);
    }

    public static string ReadChain(string relative)
    {
        var root = ChainRoot ?? throw new DirectoryNotFoundException(
            "Could not locate the sufi-chain root (.gitmodules, hosts, and sufi-platform).");
        var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(path);
        }

        return File.ReadAllText(path);
    }

    private static string ResolvePlatformRoot()
    {
        var overridePath = Environment.GetEnvironmentVariable("SUFI_PLATFORM_ROOT");
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            if (!IsPlatformRoot(overridePath))
            {
                throw new DirectoryNotFoundException(
                    $"SUFI_PLATFORM_ROOT is set but is not a valid platform root: {overridePath}");
            }

            return Path.GetFullPath(overridePath);
        }

        var fromBase = WalkUp(AppContext.BaseDirectory, IsPlatformRoot);
        if (fromBase is not null)
        {
            return fromBase;
        }

        var fromCurrent = WalkUp(Directory.GetCurrentDirectory(), IsPlatformRoot);
        if (fromCurrent is not null)
        {
            return fromCurrent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the sufi-platform root (SufiChain.SufiPlatform.slnx and a modules folder). " +
            $"Start folders tried: {AppContext.BaseDirectory}; {Directory.GetCurrentDirectory()}");
    }

    private static string? ResolveChainRoot()
    {
        var overridePath = Environment.GetEnvironmentVariable("SUFI_CHAIN_ROOT");
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return IsChainRoot(overridePath) ? Path.GetFullPath(overridePath) : null;
        }

        return WalkUp(AppContext.BaseDirectory, IsChainRoot)
            ?? WalkUp(Directory.GetCurrentDirectory(), IsChainRoot);
    }

    private static bool IsPlatformRoot(string path)
    {
        return File.Exists(Path.Combine(path, "SufiChain.SufiPlatform.slnx"))
            && Directory.Exists(Path.Combine(path, "modules"));
    }

    private static bool IsChainRoot(string path)
    {
        return File.Exists(Path.Combine(path, ".gitmodules"))
            && Directory.Exists(Path.Combine(path, "hosts"))
            && IsPlatformRoot(Path.Combine(path, "sufi-platform"));
    }

    private static string? WalkUp(string start, Func<string, bool> match)
    {
        var directory = new DirectoryInfo(start);
        while (directory is not null)
        {
            if (match(directory.FullName))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
