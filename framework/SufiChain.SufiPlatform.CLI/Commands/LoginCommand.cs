using System.Net;
using Spectre.Console;
using Spectre.Console.Cli;
using SufiChain.SufiPlatform.CLI.Auth;

namespace SufiChain.SufiPlatform.CLI.Commands;

public class LoginCommand : AsyncCommand<LoginCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandOption("--authority")]
        public string Authority { get; set; } = AuthorizationCodeLogin.DefaultAuthority;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        var (verifier, challenge) = Pkce.Create();
        var state = Guid.NewGuid().ToString("N");
        var url = AuthorizationCodeLogin.BuildAuthorizeUrl(settings.Authority, challenge, state);
        AnsiConsole.MarkupLine("Open this address and sign in:");
        AnsiConsole.WriteLine(url);
        string code;
        try
        {
            code = await LoopbackCodeListener.WaitForCodeAsync(CancellationToken.None);
        }
        catch (HttpListenerException)
        {
            AnsiConsole.MarkupLine("[red]Could not listen on {0}.[/]", Markup.Escape(AuthorizationCodeLogin.RedirectUri));
            return 1;
        }

        using var http = new HttpClient();
        var credential = await AuthorizationCodeLogin.ExchangeAsync(http, settings.Authority, code, verifier);
        new FileCliCredentialStore().Write(credential);
        AnsiConsole.MarkupLine("[green]Signed in.[/]");
        return 0;
    }
}
