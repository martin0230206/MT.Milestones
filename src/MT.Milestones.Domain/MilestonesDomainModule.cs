using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace MT.Milestones;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(MilestonesDomainSharedModule)
)]
public class MilestonesDomainModule : AbpModule
{

}
