using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>使用可共用記憶體資料庫的不同連線，測試宿主取代及獨立實體交易。</summary>
[DependsOn(
    typeof(MilestonesApplicationTestModule),
    typeof(MilestonesEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
)]
public class MilestonesEntityFrameworkCoreTestModule : AbpModule
{
    private AbpUnitTestSqliteDatabase? _database;

    /// <summary>建立 SQLite 資料表、宿主 DbContext、測試權限來源及採購單里程碑定義。</summary>
    /// <param name="context">目前模組的依賴注入設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        _database = new AbpUnitTestSqliteDatabase();
        using var bootstrap = new MilestonesTestDbContext(
            new DbContextOptionsBuilder<MilestonesTestDbContext>().UseSqlite(_database.ConnectionString).Options);
        _database.CreateTables(bootstrap);

        context.Services.AddAbpDbContext<MilestonesTestDbContext>(
            options => options.ReplaceDbContext<IMilestonesDbContext>());
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionStore, MilestoneTestPermissionStore>());

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = _database.ConnectionString;
        });
        Configure<AbpDbContextOptions>(options => options.UseSqlite());

        Configure<MilestoneOptions>(options =>
        {
            options.Entities.Add<MilestoneTestOrder>(MilestoneTestDefinitionProvider.EntityType, order => order.Number);
            options.DefinitionProviders.Add<MilestoneTestDefinitionProvider>();
        });
    }

    /// <summary>在測試宿主關閉後釋放共用記憶體資料庫。</summary>
    /// <param name="context">正在關閉的 ABP 應用程式。</param>
    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _database?.Dispose();
    }
}
