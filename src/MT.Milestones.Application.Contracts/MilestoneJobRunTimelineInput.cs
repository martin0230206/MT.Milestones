using System.ComponentModel.DataAnnotations;

namespace MT.Milestones;

/// <summary>指定欲查閱單次執行時間軸的三項識別值。</summary>
public sealed class MilestoneJobRunTimelineInput
{
    /// <summary>取得或設定排程的實體類型短名。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxEntityTypeLength)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定對應里程碑業務單號的固定排程代碼。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxBusinessKeyLength)]
    public string JobKey { get; set; } = string.Empty;

    /// <summary>取得或設定與里程碑實體識別值相同格式的執行識別值。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxEntityIdLength)]
    public string RunId { get; set; } = string.Empty;
}
