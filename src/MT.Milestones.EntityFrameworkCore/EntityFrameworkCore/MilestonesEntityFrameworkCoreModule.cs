using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>註冊里程碑的 EF Core 儲存及可取代的 DbContext。</summary>
[DependsOn(
    typeof(MilestonesDomainModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class MilestonesEntityFrameworkCoreModule : AbpModule
{
    /// <summary>配置預設資料內容，並註冊只追加及查閱的儲存服務。</summary>
    /// <param name="context">目前模組的依賴注入設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<MilestonesDbContext>(
            options => options.ReplaceDbContext<IMilestonesDbContext>());
        context.Services.AddTransient<IMilestoneRepository, EfCoreMilestoneRepository>();
        context.Services.AddTransient<IMilestoneJobRunRepository, EfCoreMilestoneJobRunRepository>();
    }
}
