namespace SufiChain.SufiPlatform.CLI.Auth;

public sealed class CliLoginRequiredException : InvalidOperationException
{
    public const string MessageText = "run `sufi login` first";

    public CliLoginRequiredException()
        : base(MessageText)
    {
    }
}
