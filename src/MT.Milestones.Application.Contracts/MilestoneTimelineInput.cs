using System.ComponentModel.DataAnnotations;

namespace MT.Milestones;

/// <summary>指定要依實體識別值或業務單號查閱的單據。</summary>
public sealed class MilestoneTimelineInput
{
    /// <summary>取得或設定要查詢的實體類型短名。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxEntityTypeLength)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定單號或已格式化的實體識別值。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxEntityIdLength)]
    public string Value { get; set; } = string.Empty;

    /// <summary>取得或設定是否依業務單號查詢。停用時依實體識別值查詢。</summary>
    public bool UseBusinessKey { get; set; }
}
