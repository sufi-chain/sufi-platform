using System.Text.Json;

namespace SufiChain.SufiPlatform.CLI.Auth;

public sealed class FileCliCredentialStore : ICliCredentialStore
{
    private readonly string _path;

    public FileCliCredentialStore(string? path = null)
    {
        _path = string.IsNullOrWhiteSpace(path) ? DefaultPath() : path;
    }

    public static string DefaultPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".sufi", "cli-credential.json");

    public CliCredential? TryRead()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var credential = JsonSerializer.Deserialize<CliCredential>(File.ReadAllText(_path));
        return credential is null || string.IsNullOrWhiteSpace(credential.AccessToken) ? null : credential;
    }

    public void Write(CliCredential credential)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
            RestrictToCurrentUser(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(credential));
        RestrictToCurrentUser(_path);
    }

    public void Clear()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private static void RestrictToCurrentUser(string path)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        var mode = Directory.Exists(path)
            ? UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            : UnixFileMode.UserRead | UnixFileMode.UserWrite;
        File.SetUnixFileMode(path, mode);
    }
}
