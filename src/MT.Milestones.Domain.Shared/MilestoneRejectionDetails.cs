using System;

namespace MT.Milestones;

/// <summary>描述已明確拒絕這次業務操作的外部回應與識別資訊。</summary>
public sealed class MilestoneRejectionDetails
{
    /// <summary>取得或初始化 HTTP 回應狀態。指定時須介於 100 至 599。</summary>
    public int? HttpStatusCode { get; init; }

    /// <summary>取得或初始化來源回應識別碼。</summary>
    public string? ResponseId { get; init; }

    /// <summary>取得或初始化來源作業識別碼。</summary>
    public string? OperationId { get; init; }

    /// <summary>取得或初始化來源單次嘗試的識別碼。</summary>
    public string? AttemptId { get; init; }

    /// <summary>取得或初始化來源事件時間，保留來源提供的時間偏移。</summary>
    public DateTimeOffset? SourceOccurredAt { get; init; }
}
