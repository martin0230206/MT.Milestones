using System;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.Modularity;
using Volo.Abp.Localization;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>以可共用的 SQLite 記憶體資料庫測試宿主取代及獨立交易。</summary>
[DependsOn(
    typeof(MilestonesApplicationTestModule),
    typeof(MilestonesEntityFrameworkCoreModule),
    typeof(AbpEntityFrameworkCoreSqliteModule)
)]
public class MilestonesEntityFrameworkCoreTestModule : AbpModule
{
    private SqliteConnection? _databaseKeeper;

    /// <summary>配置測試資料庫、宿主 DbContext、權限來源及採購單與排程里程碑定義。</summary>
    /// <param name="context">目前模組的依賴注入設定內容。</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var connectionString = CreateDatabase();

        context.Services.AddAbpDbContext<MilestonesTestDbContext>(
            options => options.ReplaceDbContext<IMilestonesDbContext>());
        context.Services.Replace(ServiceDescriptor.Singleton<IPermissionStore, MilestoneTestPermissionStore>());

        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
        });
        Configure<AbpDbContextOptions>(options => options.UseSqlite());

        Configure<MilestoneOptions>(options =>
        {
            options.Entities.Add<MilestoneTestOrder>(MilestoneTestDefinitionProvider.EntityType, order => order.Number);
            options.Entities.Add<MilestoneTestJobRun>(MilestoneTestJobRun.EntityType, run => run.JobKey);
            options.Entities.Add<MilestoneTestArchivedJobRun>(
                MilestoneTestArchivedJobRun.EntityType, _ => MilestoneTestJobRun.Import);
            options.JobRuns.Add(MilestoneTestJobRun.EntityType, MilestoneTestJobRun.Import,
                MilestoneTestJobRun.Started, MilestoneTestJobRun.Completed, MilestoneTestJobRun.Failed,
                new FixedLocalizableString("ERP 匯入"));
            options.JobRuns.Add(MilestoneTestJobRun.EntityType, MilestoneTestJobRun.Export,
                MilestoneTestJobRun.Started, MilestoneTestJobRun.Completed, MilestoneTestJobRun.Failed);
            options.DefinitionProviders.Add<MilestoneTestDefinitionProvider>();
        });
    }

    /// <summary>在測試宿主關閉後釋放維持記憶體資料庫的連線。</summary>
    /// <param name="context">正在關閉的 ABP 應用程式。</param>
    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _databaseKeeper?.Dispose();
    }

    /// <summary>建立具獨立名稱的記憶體資料庫，並開啟保留此資料庫的連線。</summary>
    /// <returns>工作單元用來開啟獨立連線的共用資料庫連線字串。</returns>
    /// <exception cref="SqliteException">SQLite 無法建立資料庫或資料表。</exception>
    private string CreateDatabase()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = $"milestones-tests-{Guid.NewGuid():N}",
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            Pooling = false
        }.ToString();

        var keeper = new SqliteConnection(connectionString);
        try
        {
            keeper.Open();
            using var bootstrap = new MilestonesTestDbContext(
                new DbContextOptionsBuilder<MilestonesTestDbContext>().UseSqlite(connectionString).Options);
            bootstrap.Database.EnsureCreated();

            _databaseKeeper = keeper;
            return connectionString;
        }
        catch
        {
            keeper.Dispose();
            throw;
        }
    }
}
