using Volo.Abp.Localization;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>提供可供測試使用的實體短名、里程碑名稱及顯示文字。</summary>
public sealed class MilestoneTestDefinitionProvider : MilestoneDefinitionProvider
{
    /// <summary>測試採購單的實體類型短名。</summary>
    public const string EntityType = "Order";

    /// <summary>採購單匯入完成的里程碑名稱。</summary>
    public const string Imported = "Imported";

    /// <summary>採購單送出失敗的里程碑名稱。</summary>
    public const string Failed = "Failed";

    /// <summary>來源明確拒絕採購單的里程碑名稱。</summary>
    public const string Rejected = "Rejected";

    /// <summary>採購單重試成功的里程碑名稱。</summary>
    public const string Retried = "Retried";

    /// <summary>登錄測試會寫入的里程碑名稱。</summary>
    /// <param name="context">目前的定義登錄內容。</param>
    public override void Define(IMilestoneDefinitionContext context)
    {
        var order = context.AddGroup(EntityType);
        order.Add(Imported, new FixedLocalizableString("已匯入"));
        order.Add(Failed);
        order.Add(Rejected);
        order.Add(Retried);

        var job = context.AddGroup(MilestoneTestJobRun.EntityType);
        job.Add(MilestoneTestJobRun.Started);
        job.Add(MilestoneTestJobRun.Completed);
        job.Add(MilestoneTestJobRun.Failed);
        job.Add(MilestoneTestJobRun.Step);

        context.AddGroup(MilestoneTestArchivedJobRun.EntityType).Add(MilestoneTestJobRun.Started);
    }
}
