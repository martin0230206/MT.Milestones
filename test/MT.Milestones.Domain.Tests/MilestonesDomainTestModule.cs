using Volo.Abp.Modularity;

namespace MT.Milestones;

[DependsOn(
    typeof(MilestonesDomainModule),
    typeof(MilestonesTestBaseModule)
)]
public class MilestonesDomainTestModule : AbpModule
{

}
