using Volo.Abp.Modularity;

namespace MT.Milestones;

[DependsOn(
    typeof(MilestonesApplicationModule),
    typeof(MilestonesDomainTestModule)
    )]
public class MilestonesApplicationTestModule : AbpModule
{

}
