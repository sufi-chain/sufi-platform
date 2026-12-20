using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Spectre.Console;
using Spectre.Console.Cli;

namespace SufiChain.SufiPlatform.CLI.Commands;

public class UpCommand : Command<UpCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; }
    }

    public override int Execute(CommandContext context, Settings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Name))
        {
            AnsiConsole.MarkupLine("[red]sufi up requires --name.[/]");
            return 1;
        }

        var name = settings.Name.Trim();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SufiBot");
        Directory.CreateDirectory(root);
        var registryPath = Path.Combine(root, "named-servers.json");
        var registry = LoadRegistry(registryPath);

        if (registry.Servers.Any(server => server.Name == name && server.Running))
        {
            AnsiConsole.MarkupLine($"[red]The name {name} is already running.[/]");
            return 1;
        }

        var limit = ReadOpenBotLocalServerLimit();
        if (registry.Servers.Count(server => server.Running) >= limit)
        {
            AnsiConsole.WriteLine(OpenBotLocalServerLimitError(limit));
            return 1;
        }

        var port = DerivePort(name);
        var folder = Path.Combine(root, "servers", name);
        Directory.CreateDirectory(folder);
        registry.Servers.RemoveAll(server => server.Name == name);
        registry.Servers.Add(new NamedServer { Name = name, Port = port, Folder = folder, Running = true });
        File.WriteAllText(registryPath, JsonSerializer.Serialize(registry, new JsonSerializerOptions { WriteIndented = true }));
        AnsiConsole.MarkupLine($"Started [green]{name}[/] on port {port} in {folder}");
        return 0;
    }

    private static int DerivePort(string name)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(name));
        var value = (digest[0] << 8) | digest[1];
        return 20000 + (value % 20000);
    }

    private static int ReadOpenBotLocalServerLimit()
    {
        var path = @"D:\Projects\SufiLabs\oss\openbot\packages\contracts\src\ipc-team-host.ts";
        var source = File.ReadAllText(path);
        var match = Regex.Match(source, @"export const LOCAL_SERVER_LIMIT = (\d+);");
        if (!match.Success)
        {
            throw new InvalidOperationException("OpenBot LOCAL_SERVER_LIMIT was not found.");
        }

        return int.Parse(match.Groups[1].Value);
    }

    private static string OpenBotLocalServerLimitError(int limit)
    {
        var path = @"D:\Projects\SufiLabs\oss\openbot\packages\i18n\src\messages\en\error\remote.ts";
        var source = File.ReadAllText(path);
        var match = Regex.Match(source, "\"error.remote.localServerLimit\":\\s*\"([^\"]+)\"");
        if (!match.Success)
        {
            throw new InvalidOperationException("OpenBot local server limit error was not found.");
        }

        return match.Groups[1].Value.Replace("{limit}", limit.ToString());
    }

    private static NamedServerRegistry LoadRegistry(string path)
    {
        if (!File.Exists(path))
        {
            return new NamedServerRegistry();
        }

        return JsonSerializer.Deserialize<NamedServerRegistry>(File.ReadAllText(path)) ?? new NamedServerRegistry();
    }

    private sealed class NamedServerRegistry
    {
        public List<NamedServer> Servers { get; set; } = [];
    }

    private sealed class NamedServer
    {
        public string Name { get; set; } = "";
        public int Port { get; set; }
        public string Folder { get; set; } = "";
        public bool Running { get; set; }
    }
}
