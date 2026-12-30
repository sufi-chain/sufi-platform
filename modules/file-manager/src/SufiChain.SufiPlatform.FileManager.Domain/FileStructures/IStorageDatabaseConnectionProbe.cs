using System.Threading;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.FileManager.FileStructures;

/// <summary>Opens a connection with the database driver the module is running on.</summary>
public interface IStorageDatabaseConnectionProbe
{
    Task ProbeAsync(string connectionString, CancellationToken cancellationToken = default);
}
