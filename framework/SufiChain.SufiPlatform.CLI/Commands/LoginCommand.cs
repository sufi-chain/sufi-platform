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

        [CommandOption("--timeout")]
        public int TimeoutSeconds { get; set; } = (int)AuthorizationCodeLogin.DefaultLoopbackTimeout.TotalSeconds;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        string authority;
        try
        {
            authority = AuthorizationCodeLogin.RequireSecureAuthority(settings.Authority);
        }
        catch (InvalidOperationException exception)
        {
            AnsiConsole.MarkupLine("[red]{0}[/]", Markup.Escape(exception.Message));
            return 1;
        }

        if (settings.TimeoutSeconds <= 0)
        {
            AnsiConsole.MarkupLine("[red]The login timeout must be positive.[/]");
            return 1;
        }

        var (verifier, challenge) = Pkce.Create();
        var state = AuthorizationCodeLogin.CreateState();
        var url = AuthorizationCodeLogin.BuildAuthorizeUrl(authority, challenge, state);
        AnsiConsole.MarkupLine("Open this address and sign in:");
        AnsiConsole.WriteLine(url);
        string code;
        try
        {
            code = await LoopbackCodeListener.WaitForCodeAsync(
                state,
                AuthorizationCodeLogin.RedirectUri,
                TimeSpan.FromSeconds(settings.TimeoutSeconds));
        }
        catch (HttpListenerException)
        {
            AnsiConsole.MarkupLine("[red]Could not listen on {0}.[/]", Markup.Escape(AuthorizationCodeLogin.RedirectUri));
            return 1;
        }
        catch (TimeoutException exception)
        {
            AnsiConsole.MarkupLine("[red]{0}[/]", Markup.Escape(exception.Message));
            return 1;
        }
        catch (InvalidOperationException exception)
        {
            AnsiConsole.MarkupLine("[red]{0}[/]", Markup.Escape(exception.Message));
            return 1;
        }

        using var http = new HttpClient();
        var credential = await AuthorizationCodeLogin.ExchangeAsync(http, authority, code, verifier);
        new FileCliCredentialStore().Write(credential);
        AnsiConsole.MarkupLine("[green]Signed in.[/]");
        return 0;
    }
}
