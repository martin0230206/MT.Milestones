using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace MT.Milestones;

[DependsOn(
    typeof(MilestonesApplicationContractsModule),
    typeof(AbpHttpClientModule))]
public class MilestonesHttpApiClientModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClientProxies(
            typeof(MilestonesApplicationContractsModule).Assembly,
            MilestonesRemoteServiceConsts.RemoteServiceName
        );

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<MilestonesHttpApiClientModule>();
        });

    }
}
