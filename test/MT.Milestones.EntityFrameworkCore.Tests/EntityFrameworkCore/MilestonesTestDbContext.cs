using System;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>模擬使用端將採購單與里程碑放入同一個 DbContext。</summary>
/// <param name="options">SQLite 共用記憶體資料庫的設定。</param>
public sealed class MilestonesTestDbContext(DbContextOptions<MilestonesTestDbContext> options)
    : AbpDbContext<MilestonesTestDbContext>(options), IMilestonesDbContext
{
    /// <summary>取得實際參與業務交易的測試採購單。</summary>
    public DbSet<MilestoneTestOrder> Orders => Set<MilestoneTestOrder>();

    /// <inheritdoc />
    public DbSet<Milestone> Milestones => Set<Milestone>();

    /// <summary>建立無 schema 的 SQLite 測試模型。</summary>
    /// <param name="builder">目前的 EF Core 模型建構器。</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureMilestones(tablePrefix: "", schema: null);
        builder.Entity<MilestoneTestOrder>(order =>
        {
            order.ToTable("TestOrders");
            order.ConfigureByConvention();
            order.Property(item => item.Number).IsRequired();
        });
    }
}

/// <summary>供測試交易與業務單號查閱的採購單實體。</summary>
public sealed class MilestoneTestOrder : Entity<Guid>
{
    /// <summary>供 EF Core 還原已儲存採購單。</summary>
    private MilestoneTestOrder()
    {
    }

    /// <summary>以指定主鍵及單號建立採購單。</summary>
    /// <param name="id">採購單識別碼，可用來重現跨租戶相同識別。</param>
    /// <param name="number">業務單號。</param>
    public MilestoneTestOrder(Guid id, string number) : base(id)
    {
        Number = number;
    }

    /// <summary>取得傳給里程碑服務的業務單號。</summary>
    public string Number { get; private set; } = null!;

    /// <summary>取得測試採購單是否已儲存為拒絕狀態。</summary>
    public bool IsRejected { get; private set; }

    /// <summary>將測試採購單更新為已拒絕，供呼叫端工作單元提交。</summary>
    public void MarkRejected()
    {
        IsRejected = true;
    }
}
