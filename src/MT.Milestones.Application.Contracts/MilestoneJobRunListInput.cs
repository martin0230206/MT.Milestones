using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace MT.Milestones;

/// <summary>指定要分頁查閱的排程與選用狀態條件。</summary>
public sealed class MilestoneJobRunListInput : PagedResultRequestDto
{
    /// <summary>取得或設定排程的實體類型短名。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxEntityTypeLength)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定對應里程碑業務單號的固定排程代碼。</summary>
    [Required]
    [StringLength(MilestoneConsts.MaxBusinessKeyLength)]
    public string JobKey { get; set; } = string.Empty;

    /// <summary>取得或設定執行狀態條件。空值時列出所有狀態。</summary>
    [EnumDataType(typeof(MilestoneJobRunStatus))]
    public MilestoneJobRunStatus? Status { get; set; }
}
