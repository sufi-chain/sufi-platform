using Spectre.Console;
using Spectre.Console.Cli;
using SufiChain.SufiPlatform.CLI.Auth;

namespace SufiChain.SufiPlatform.CLI.Commands;

public class LogoutCommand : Command<LogoutCommand.Settings>
{
    public class Settings : CommandSettings
    {
    }

    public override int Execute(CommandContext context, Settings settings)
    {
        new FileCliCredentialStore().Clear();
        AnsiConsole.MarkupLine("Signed out.");
        return 0;
    }
}
