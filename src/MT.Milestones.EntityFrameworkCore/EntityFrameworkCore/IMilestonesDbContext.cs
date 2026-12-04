using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>供使用端以業務 DbContext 取代的里程碑儲存介面。</summary>
[ConnectionStringName(MilestonesDbProperties.ConnectionStringName)]
public interface IMilestonesDbContext : IEfCoreDbContext
{
    /// <summary>取得里程碑集合，供儲存層追加與查閱。</summary>
    DbSet<Milestone> Milestones { get; }
}
