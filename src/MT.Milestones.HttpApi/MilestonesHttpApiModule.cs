using Localization.Resources.AbpUi;
using MT.Milestones.Localization;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Microsoft.Extensions.DependencyInjection;

namespace MT.Milestones;

[DependsOn(
    typeof(MilestonesApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule))]
public class MilestonesHttpApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(MilestonesHttpApiModule).Assembly);
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Get<MilestonesResource>()
                .AddBaseTypes(typeof(AbpUiResource));
        });
    }
}
