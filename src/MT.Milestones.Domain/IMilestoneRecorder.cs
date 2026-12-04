using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;

namespace MT.Milestones;

/// <summary>以明確的業務時點嘗試追加里程碑，並由套件記錄自身錯誤。</summary>
/// <remarks>套件端的驗證、序列化、取消及寫入問題均交由技術日誌處理。</remarks>
public interface IMilestoneRecorder
{
    /// <summary>目前工作單元成功提交後，獨立嘗試寫入成功或資訊紀錄。無工作單元時立即嘗試。</summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="data">選填的可序列化附加資料。</param>
    /// <param name="summary">選填且可顯示的摘要。</param>
    /// <param name="actor">未登入時用於顯示的操作者名稱。</param>
    /// <param name="outcome">要儲存的成功或資訊結果。</param>
    /// <param name="cancellationToken">可取消紀錄準備或立即寫入。業務提交後的延後寫入由套件自行處理。</param>
    /// <returns>完成安排、立即嘗試寫入，或記錄技術錯誤的工作。</returns>
    Task RecordAsync<TEntity>(
        TEntity entity,
        string name,
        object? data = null,
        string? summary = null,
        string? actor = null,
        MilestoneOutcome outcome = MilestoneOutcome.Success,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity;

    /// <summary>目前工作單元成功提交後，獨立嘗試寫入業務拒絕紀錄。無工作單元時立即嘗試。</summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="reasonCode">已知且可供後台辨識的拒絕原因代碼。</param>
    /// <param name="summary">可顯示的拒絕摘要。</param>
    /// <param name="details">選填的結構化拒絕明細。</param>
    /// <param name="cancellationToken">可取消紀錄準備或立即寫入。業務提交後的延後寫入由套件自行處理。</param>
    /// <returns>完成安排、立即嘗試寫入，或記錄技術錯誤的工作。</returns>
    Task RecordRejectionAsync<TEntity>(
        TEntity entity,
        string name,
        string reasonCode,
        string summary,
        MilestoneRejectionDetails? details = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity;

    /// <summary>
    /// 以獨立交易立即嘗試保存失敗紀錄。套件端錯誤寫入技術日誌，呼叫端可接續處理原業務例外。
    /// </summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="exception">原業務例外。省略摘要時會儲存其類型名稱。</param>
    /// <param name="data">選填的可序列化附加資料。</param>
    /// <param name="summary">使用端明確指定且可顯示的摘要。</param>
    /// <param name="actor">未登入時用於顯示的操作者名稱。</param>
    /// <param name="cancellationToken">可取消這次失敗紀錄的準備或寫入，取消狀況會寫入技術日誌。</param>
    /// <returns>完成獨立寫入或技術日誌的工作。</returns>
    Task RecordFailureAsync<TEntity>(
        TEntity entity,
        string name,
        Exception exception,
        object? data = null,
        string? summary = null,
        string? actor = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity;
}
