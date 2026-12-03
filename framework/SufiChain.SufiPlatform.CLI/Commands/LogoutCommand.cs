using Spectre.Console;
using Spectre.Console.Cli;
using SufiChain.SufiPlatform.CLI.Auth;

namespace SufiChain.SufiPlatform.CLI.Commands;

public class LogoutCommand : AsyncCommand<LogoutCommand.Settings>
{
    public class Settings : CommandSettings
    {
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        var store = new FileCliCredentialStore();
        using var http = new HttpClient();
        try
        {
            await AuthorizationCodeLogin.LogoutAsync(store, http);
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
        {
            AnsiConsole.MarkupLine("[red]{0}[/]", Markup.Escape(exception.Message));
            return 1;
        }

        AnsiConsole.MarkupLine("Signed out.");
        return 0;
    }
}
