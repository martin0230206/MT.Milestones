using Volo.Abp.Application;
using Volo.Abp.Modularity;
using Volo.Abp.Authorization;

namespace MT.Milestones;

[DependsOn(
    typeof(MilestonesDomainSharedModule),
    typeof(AbpDddApplicationContractsModule),
    typeof(AbpAuthorizationModule)
    )]
public class MilestonesApplicationContractsModule : AbpModule
{

}
