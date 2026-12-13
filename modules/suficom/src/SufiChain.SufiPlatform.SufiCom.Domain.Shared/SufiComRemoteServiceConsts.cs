namespace SufiChain.SufiPlatform.SufiCom;

/// <summary>
/// Remote service name used by Communications HttpApi and HttpApi.Client proxies.
/// </summary>
public static class SufiComRemoteServiceConsts
{
    /// <summary>
    /// RemoteServices configuration key and <c>[RemoteService(Name = ...)]</c> value.
    /// </summary>
    public const string RemoteServiceName = "SufiCom";

    /// <summary>
    /// Conventional controller root path segment (<c>api/communications/...</c>).
    /// </summary>
    public const string ModuleName = "suficom";
}
