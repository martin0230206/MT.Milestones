using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MT.Milestones.Localization;
using MT.Milestones.Web.Menus;
using Volo.Abp.AspNetCore.Mvc.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared;
using Volo.Abp.Modularity;
using Volo.Abp.UI.Navigation;
using Volo.Abp.VirtualFileSystem;

namespace MT.Milestones.Web;

/// <summary>載入現有 ASP.NET Core MVC 主機中的里程碑頁面與選單。</summary>
[DependsOn(
    typeof(MilestonesApplicationContractsModule),
    typeof(AbpAspNetCoreMvcUiThemeSharedModule))]
public class MilestonesWebModule : AbpModule
{
    /// <summary>註冊 Razor 組件和頁面模型驗證使用的本地化資源。</summary>
    /// <param name="context">目前 ABP 模組的服務設定內容。</param>
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.PreConfigure<AbpMvcDataAnnotationsLocalizationOptions>(options =>
        {
            options.AddAssemblyResource(typeof(MilestonesResource), typeof(MilestonesWebModule).Assembly);
        });

        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(MilestonesWebModule).Assembly);
        });
    }

    /// <summary>註冊網站選單與嵌入資源，並為開發環境啟用 Razor 執行期編譯。</summary>
    /// <param name="context">目前 ABP 模組的服務設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        Configure<AbpNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new MilestonesMenuContributor());
        });

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<MilestonesWebModule>();
        });

        Configure<RazorPagesOptions>(options =>
        {
            //Configure authorization.
        });

        if (hostingEnvironment.IsDevelopment())
        {
            context.Services.AddRazorPages()
                .AddRazorRuntimeCompilation();
        }
    }
}
