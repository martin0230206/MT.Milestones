namespace MT.Milestones;

/// <summary>表示宿主登錄的一支可查閱排程。</summary>
public sealed class MilestoneJobOptionDto
{
    /// <summary>取得或設定底層里程碑的實體類型短名。</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定固定排程代碼，對應里程碑的業務單號。</summary>
    public string JobKey { get; set; } = string.Empty;

    /// <summary>取得或設定依目前語系顯示的排程名稱。</summary>
    public string DisplayName { get; set; } = string.Empty;
}
