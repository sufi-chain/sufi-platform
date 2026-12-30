using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.EntityFrameworkCore;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace SufiChain.SufiPlatform.FileManager.Repositories;

public class EfCoreStorageDatabaseConnectionProbe : IStorageDatabaseConnectionProbe, ITransientDependency
{
    private readonly IDbContextProvider<ISufiFileManagerDbContext> _dbContextProvider;

    public EfCoreStorageDatabaseConnectionProbe(IDbContextProvider<ISufiFileManagerDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task ProbeAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        var db = await _dbContextProvider.GetDbContextAsync();
        var factory = DbProviderFactories.GetFactory(db.Database.GetDbConnection())
            ?? throw new InvalidOperationException("The active database provider has no connection factory.");

        await using var connection = factory.CreateConnection()
            ?? throw new InvalidOperationException("The active database provider cannot create connections.");
        connection.ConnectionString = connectionString;
        await connection.OpenAsync(cancellationToken);
        await connection.CloseAsync();
    }
}
