using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace MT.Milestones.EntityFrameworkCore;

[DependsOn(
    typeof(MilestonesDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class MilestonesEntityFrameworkCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<MilestonesDbContext>(options =>
        {
            options.AddDefaultRepositories<IMilestonesDbContext>(includeAllEntities: true);
            
            /* Add custom repositories here. Example:
            * options.AddRepository<Question, EfCoreQuestionRepository>();
            */
        });
    }
}
