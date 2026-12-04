using System;

namespace MT.Milestones;

/// <summary>表示同站後台可顯示的單筆里程碑。</summary>
public sealed class MilestoneTimelineItemDto
{
    /// <summary>取得或設定里程碑識別碼。</summary>
    public Guid Id { get; set; }

    /// <summary>取得或設定實體類型短名。</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>取得或設定實體的固定格式識別值。</summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>取得或設定選填的業務單號。</summary>
    public string? BusinessKey { get; set; }

    /// <summary>取得或設定儲存時使用的里程碑名稱。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>取得或設定目前語系的里程碑顯示名稱。</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>取得或設定此次業務操作的結果。</summary>
    public MilestoneOutcome Outcome { get; set; }

    /// <summary>取得或設定 ABP 時鐘記錄的發生時間。</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>取得或設定選填且可呈現於畫面的摘要。</summary>
    public string? Summary { get; set; }

    /// <summary>取得或設定業務拒絕紀錄的原因代碼。</summary>
    public string? ReasonCode { get; set; }

    /// <summary>取得或設定業務拒絕紀錄的選填明細。</summary>
    public MilestoneRejectionDetails? RejectionDetails { get; set; }

    /// <summary>取得或設定選填的操作者名稱。</summary>
    public string? Actor { get; set; }

    /// <summary>取得或設定選填的作業關聯識別碼。</summary>
    public string? CorrelationId { get; set; }
}
