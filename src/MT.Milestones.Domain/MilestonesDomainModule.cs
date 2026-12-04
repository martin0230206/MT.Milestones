using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace MT.Milestones;

/// <summary>載入 ABP 領域基礎並提供里程碑定義、記錄與查閱服務。</summary>
[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(MilestonesDomainSharedModule)
)]
public class MilestonesDomainModule : AbpModule
{
    /// <summary>註冊記錄、查閱、定義及使用端選項。</summary>
    /// <param name="context">目前模組的依賴注入設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddOptions<MilestoneOptions>();
        context.Services.AddSingleton<IMilestoneDefinitionManager, MilestoneDefinitionManager>();
        context.Services.AddTransient<IMilestoneReader, MilestoneReader>();
        context.Services.AddTransient<IMilestoneRecorder, MilestoneRecorder>();
    }
}
