using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>供尚未以宿主業務 DbContext 取代時使用的里程碑資料內容。</summary>
[ConnectionStringName(MilestonesDbProperties.ConnectionStringName)]
public class MilestonesDbContext : AbpDbContext<MilestonesDbContext>, IMilestonesDbContext
{
    /// <summary>以 ABP 提供的連線與模型選項建立資料內容。</summary>
    /// <param name="options">EF Core 的資料庫選項。</param>
    public MilestonesDbContext(DbContextOptions<MilestonesDbContext> options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public DbSet<Milestone> Milestones => Set<Milestone>();

    /// <summary>將里程碑資料表及索引加入模型。</summary>
    /// <param name="builder">目前的模型建構器。</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureMilestones();
    }
}
