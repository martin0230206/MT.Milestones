using System;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>使宿主可將里程碑資料表與索引納入自己的模型及資料庫移轉。</summary>
public static class MilestonesDbContextModelCreatingExtensions
{
    /// <summary>使用模組預設值或宿主設定的前綴與 schema 對應里程碑資料表。</summary>
    /// <param name="builder">宿主的 EF Core 模型建構器。</param>
    /// <exception cref="ArgumentNullException">模型建構器或前綴未提供。</exception>
    public static void ConfigureMilestones(this ModelBuilder builder)
    {
        builder.ConfigureMilestones(MilestonesDbProperties.DbTablePrefix, MilestonesDbProperties.DbSchema);
    }

    /// <summary>以個別 DbContext 指定的前綴與 schema 對應里程碑資料表。</summary>
    /// <param name="builder">宿主的 EF Core 模型建構器。</param>
    /// <param name="tablePrefix">要加在資料表名稱前的文字，可為空字串。</param>
    /// <param name="schema">指定的 schema。傳入空值時交由資料庫提供者決定。</param>
    /// <exception cref="ArgumentNullException">模型建構器或前綴未提供。</exception>
    public static void ConfigureMilestones(this ModelBuilder builder, string tablePrefix, string? schema)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(tablePrefix);

        builder.Entity<Milestone>(milestone =>
        {
            milestone.ToTable(tablePrefix + MilestonesDbProperties.TableName, schema);
            milestone.ConfigureByConvention();

            milestone.Property(item => item.EntityType).IsRequired().HasMaxLength(MilestoneConsts.MaxEntityTypeLength);
            milestone.Property(item => item.EntityId).IsRequired().HasMaxLength(MilestoneConsts.MaxEntityIdLength);
            milestone.Property(item => item.BusinessKey).HasMaxLength(MilestoneConsts.MaxBusinessKeyLength);
            milestone.Property(item => item.Name).IsRequired().HasMaxLength(MilestoneConsts.MaxNameLength);
            milestone.Property(item => item.Outcome).HasConversion<byte>().IsRequired();
            milestone.Property(item => item.OccurredAt).IsRequired();
            milestone.Property(item => item.Actor).HasMaxLength(MilestoneConsts.MaxActorLength);
            milestone.Property(item => item.CorrelationId).HasMaxLength(MilestoneConsts.MaxCorrelationIdLength);
            milestone.Property(item => item.Summary).HasMaxLength(MilestoneConsts.MaxSummaryLength);

            milestone.HasIndex(item => new { item.TenantId, item.EntityType, item.EntityId, item.OccurredAt, item.Id });
            milestone.HasIndex(item => new { item.TenantId, item.EntityType, item.BusinessKey, item.OccurredAt, item.Id });
            milestone.HasIndex(item => new { item.TenantId, item.Name, item.Outcome, item.OccurredAt });
        });
    }
}
