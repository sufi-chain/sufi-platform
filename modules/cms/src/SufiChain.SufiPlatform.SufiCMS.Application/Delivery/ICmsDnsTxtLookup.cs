namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public interface ICmsDnsTxtLookup
{
    Task<IReadOnlyList<string>> QueryTxtAsync(string host, TimeSpan timeout, CancellationToken cancellationToken = default);
}
