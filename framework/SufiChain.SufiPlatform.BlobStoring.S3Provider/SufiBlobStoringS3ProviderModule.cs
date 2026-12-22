using Volo.Abp.BlobStoring;
using Volo.Abp.Caching;
using Volo.Abp.Modularity;
using Volo.Abp.Security;

namespace SufiChain.SufiPlatform.BlobStoring.S3Provider;

[DependsOn(typeof(AbpBlobStoringModule), typeof(AbpCachingModule), typeof(AbpSecurityModule))]
public class SufiBlobStoringS3ProviderModule : AbpModule
{
}
