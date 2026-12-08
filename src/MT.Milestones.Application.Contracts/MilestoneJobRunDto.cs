using System;

namespace MT.Milestones;

/// <summary>表示一支排程的一次執行摘要。</summary>
public sealed class MilestoneJobRunDto
{
    /// <summary>取得或設定底層里程碑的實體類型短名。</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定對應業務單號的固定排程代碼。</summary>
    public string JobKey { get; set; } = string.Empty;

    /// <summary>取得或設定對應實體識別值的單次執行識別值。</summary>
    public string RunId { get; set; } = string.Empty;

    /// <summary>取得或設定明確開始里程碑的時間。</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>取得或設定最近一筆里程碑的時間。</summary>
    public DateTime LastActivityAt { get; set; }

    /// <summary>取得或設定明確終態的時間。尚無終態紀錄時為空。</summary>
    public DateTime? FinishedAt { get; set; }

    /// <summary>取得或設定依明確事件推導的執行狀態。</summary>
    public MilestoneJobRunStatus Status { get; set; }

    /// <summary>取得或設定最近一筆里程碑的選填摘要。</summary>
    public string? LatestSummary { get; set; }
}
