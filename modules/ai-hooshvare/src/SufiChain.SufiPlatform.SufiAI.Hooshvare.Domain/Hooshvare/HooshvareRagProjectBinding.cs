using Volo.Abp;

using Volo.Abp.Domain.Entities.Auditing;

using Volo.Abp.MultiTenancy;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public class HooshvareRagProjectBinding : FullAuditedAggregateRoot<Guid>, IMultiTenant

{

    public virtual Guid? TenantId { get; protected set; }



    public virtual Guid HooshvareId { get; protected set; }



    public virtual Guid ProjectId { get; protected set; }



    public virtual string SourceName { get; protected set; } = string.Empty;



    public virtual bool IsEnabled { get; protected set; }



    protected HooshvareRagProjectBinding()

    {

    }



    public HooshvareRagProjectBinding(

        Guid id,

        Guid? tenantId,

        Guid hooshvareId,

        Guid projectId,

        string sourceName)

        : base(id)

    {

        TenantId = tenantId;

        HooshvareId = RequireId(hooshvareId, nameof(hooshvareId));

        ProjectId = RequireId(projectId, nameof(projectId));

        SourceName = NormalizeSourceName(sourceName);

        IsEnabled = true;

    }



    public virtual void Enable() => IsEnabled = true;



    public virtual void Disable() => IsEnabled = false;



    public virtual void RenameSource(string sourceName) => SourceName = NormalizeSourceName(sourceName);



    protected virtual Guid RequireId(Guid value, string parameterName)

    {

        return value == Guid.Empty

            ? throw new ArgumentException("The value cannot be empty.", parameterName)

            : value;

    }



    protected virtual string NormalizeSourceName(string sourceName)

    {

        Check.NotNullOrWhiteSpace(sourceName, nameof(sourceName));

        return HooshvareRagSourceNames.Normalize(sourceName)!;

    }

}

