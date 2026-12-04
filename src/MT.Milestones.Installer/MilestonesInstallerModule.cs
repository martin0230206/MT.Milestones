using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace MT.Milestones;

[DependsOn(
    typeof(AbpVirtualFileSystemModule)
    )]
public class MilestonesInstallerModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<MilestonesInstallerModule>();
        });
    }
}
