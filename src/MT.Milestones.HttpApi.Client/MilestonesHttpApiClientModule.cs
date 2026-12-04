using Volo.Abp.Http.Client;
using Volo.Abp.Modularity;
using Volo.Abp.VirtualFileSystem;

namespace MT.Milestones;

/// <summary>保留官方範本的 HTTP 客戶端模組與虛擬檔案載入方式。</summary>
[DependsOn(
    typeof(MilestonesApplicationContractsModule),
    typeof(AbpHttpClientModule))]
public class MilestonesHttpApiClientModule : AbpModule
{
    /// <summary>註冊客戶端模組內嵌的虛擬檔案。同站查閱服務由使用端直接注入。</summary>
    /// <param name="context">目前模組的依賴注入設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<MilestonesHttpApiClientModule>();
        });
    }
}
