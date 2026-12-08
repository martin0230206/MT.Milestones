namespace MT.Milestones;

/// <summary>以已持久化的明確開始與終態里程碑推導的排程執行狀態。</summary>
public enum MilestoneJobRunStatus
{
    /// <summary>已有開始紀錄，尚未保存明確的結束紀錄。</summary>
    Started = 1,

    /// <summary>已有明確的成功結束紀錄。</summary>
    Completed = 2,

    /// <summary>已有明確的失敗結束紀錄。</summary>
    Failed = 3
}
