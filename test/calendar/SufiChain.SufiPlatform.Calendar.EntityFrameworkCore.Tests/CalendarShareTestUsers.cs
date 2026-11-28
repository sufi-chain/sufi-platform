using SufiChain.SufiPlatform.Users;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;

public class CalendarShareTestUserRules
{
    public Guid? MissingUserId { get; set; }

    public Guid? ForeignUserId { get; set; }
}

public class CalendarShareTestUsers : IExternalUserLookupServiceProvider, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly CalendarShareTestUserRules _rules;

    public CalendarShareTestUsers(ICurrentTenant currentTenant, CalendarShareTestUserRules rules)
    {
        _currentTenant = currentTenant;
        _rules = rules;
    }

    public Task<IUserData> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty || id == _rules.MissingUserId)
        {
            return Task.FromResult<IUserData>(null!);
        }

        var tenantId = id == _rules.ForeignUserId ? Guid.NewGuid() : _currentTenant.Id;
        IUserData user = new UserData(id, "share-user", tenantId: tenantId);
        return Task.FromResult(user);
    }

    public Task<IUserData> FindByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IUserData>(null!);
    }

    public Task<List<IUserData>> SearchAsync(
        string? sorting = null,
        string? filter = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new List<IUserData>());
    }

    public Task<long> GetCountAsync(string? filter = null, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(0L);
    }
}
