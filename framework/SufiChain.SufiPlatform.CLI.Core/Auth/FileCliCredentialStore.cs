using System.Text.Json;

namespace SufiChain.SufiPlatform.CLI.Auth;

/// <summary>
/// Stores the CLI credential under the user profile.
/// On Windows the file is encrypted with DPAPI for the current user.
/// On Linux and macOS the file stays JSON and is limited to mode 0600
/// (owner read and write). DPAPI is a Windows feature, so those systems
/// do not get at-rest encryption beyond the file mode.
/// A plaintext file written by an older build is read and rewritten in the current form.
/// </summary>
public sealed class FileCliCredentialStore : ICliCredentialStore
{
    private readonly string _path;
    private readonly ICliCredentialProtector _protector;

    public FileCliCredentialStore(string? path = null, ICliCredentialProtector? protector = null)
    {
        _path = string.IsNullOrWhiteSpace(path) ? DefaultPath() : path;
        _protector = protector ?? CreateDefaultProtector();
    }

    public static string DefaultPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".sufi", "cli-credential.json");

    public static ICliCredentialProtector CreateDefaultProtector()
    {
        if (OperatingSystem.IsWindows())
        {
            return new DpapiCurrentUserCredentialProtector();
        }

        return new PlaintextCredentialProtector();
    }

    public CliCredential? TryRead()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var payload = File.ReadAllBytes(_path);
        byte[] json;
        var migrate = false;
        if (_protector.IsProtected(payload))
        {
            json = _protector.Unprotect(payload);
        }
        else
        {
            json = payload;
            migrate = true;
        }

        var credential = JsonSerializer.Deserialize<CliCredential>(json);
        if (credential is null || string.IsNullOrWhiteSpace(credential.AccessToken))
        {
            return null;
        }

        if (migrate)
        {
            Write(credential);
        }

        return credential;
    }

    public void Write(CliCredential credential)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
            RestrictToCurrentUser(directory);
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(credential);
        var payload = _protector.Protect(json);
        File.WriteAllBytes(_path, payload);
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
