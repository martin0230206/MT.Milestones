using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MT.Milestones;

/// <summary>供資料提供者實作排程執行查閱，依目前租戶隔離里程碑。</summary>
public interface IMilestoneJobRunRepository
{
    /// <summary>依排程與狀態計算執行筆數，並以開始時間由新到舊取得一頁結果。</summary>
    /// <param name="definition">排程識別欄位與開始、結束事件的定義。</param>
    /// <param name="status">選填的執行狀態。</param>
    /// <param name="skipCount">依穩定排序略過的筆數。</param>
    /// <param name="maxResultCount">這頁最多可包含的筆數。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>確認有開始事件且符合條件的總筆數與一頁資料。</returns>
    Task<(long TotalCount, List<MilestoneJobRunSummary> Items)> GetRunsAsync(
        MilestoneJobRunDefinition definition,
        MilestoneJobRunStatus? status,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    /// <summary>查閱目前租戶中符合三項識別值的單次執行里程碑。</summary>
    /// <param name="entityType">已登錄的實體類型短名。</param>
    /// <param name="jobKey">固定排程代碼。</param>
    /// <param name="runId">與資料庫實體識別值相同格式的單次執行識別值。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>時間由早到晚排列的持久化紀錄，同時間以里程碑識別碼排序。</returns>
    Task<List<Milestone>> GetRunTimelineAsync(
        string entityType, string jobKey, string runId, CancellationToken cancellationToken = default);
}

/// <summary>表示一筆由里程碑推導的排程執行摘要。</summary>
/// <param name="RunId">單次執行識別值。</param>
/// <param name="StartedAt">首筆明確開始事件的時間。</param>
/// <param name="LastActivityAt">末筆里程碑的時間。</param>
/// <param name="FinishedAt">末筆明確終態事件的時間。</param>
/// <param name="Status">明確開始與終態事件推導的狀態。</param>
/// <param name="LatestSummary">末筆里程碑的選填摘要。</param>
public sealed record MilestoneJobRunSummary(
    string RunId, DateTime StartedAt, DateTime LastActivityAt, DateTime? FinishedAt,
    MilestoneJobRunStatus Status, string? LatestSummary);
