using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace MT.Milestones;

/// <summary>載入里程碑領域、應用契約及 ABP 應用服務。</summary>
[DependsOn(
    typeof(MilestonesDomainModule),
    typeof(MilestonesApplicationContractsModule),
    typeof(AbpDddApplicationModule))]
public class MilestonesApplicationModule : AbpModule
{
}
