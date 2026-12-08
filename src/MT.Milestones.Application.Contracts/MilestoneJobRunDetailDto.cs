using System.Collections.Generic;

namespace MT.Milestones;

/// <summary>表示單次排程執行的摘要及時間軸。</summary>
public sealed class MilestoneJobRunDetailDto
{
    /// <summary>取得或設定單次執行摘要。查無明確開始紀錄時為空。</summary>
    public MilestoneJobRunDto? Run { get; set; }

    /// <summary>取得或設定明確終態事件的摘要。沒有終態或該事件未提供摘要時為空。</summary>
    public string? TerminalSummary { get; set; }

    /// <summary>取得或設定依時間順序排列的里程碑。</summary>
    public List<MilestoneTimelineItemDto> Timeline { get; set; } = [];
}
