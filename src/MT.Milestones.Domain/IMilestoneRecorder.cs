using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>以明確的業務時點追加成功、失敗、資訊或拒絕里程碑。</summary>
public interface IMilestoneRecorder
{
    /// <summary>在目前工作單元追加成功或資訊紀錄。無工作單元時另開交易並提交。</summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="data">選填的可序列化附加資料。</param>
    /// <param name="summary">選填且可顯示的摘要。</param>
    /// <param name="actor">未登入時用於顯示的操作者名稱。</param>
    /// <param name="outcome">要儲存的成功或資訊結果。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>完成登錄紀錄的工作。如果自建交易，完成時已提交。</returns>
    /// <exception cref="ArgumentNullException">實體為空。</exception>
    /// <exception cref="AbpValidationException">實體未登錄、名稱未定義或欄位超出限制。</exception>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    Task RecordAsync<TEntity>(
        TEntity entity,
        string name,
        object? data = null,
        string? summary = null,
        string? actor = null,
        MilestoneOutcome outcome = MilestoneOutcome.Success,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity;

    /// <summary>在目前工作單元追加已知結果的業務拒絕。無工作單元時另開交易並提交。</summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="reasonCode">已知且可供後台辨識的拒絕原因代碼。</param>
    /// <param name="summary">可顯示的拒絕摘要。</param>
    /// <param name="details">選填的結構化拒絕明細。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>完成登錄紀錄的工作。如果自建交易，完成時已提交。</returns>
    /// <exception cref="ArgumentNullException">實體為空。</exception>
    /// <exception cref="AbpValidationException">實體未登錄、名稱未定義、必填值缺失，或欄位不符限制。</exception>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    Task RecordRejectionAsync<TEntity>(
        TEntity entity,
        string name,
        string reasonCode,
        string summary,
        MilestoneRejectionDetails? details = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity;

    /// <summary>
    /// 另開交易持久化失敗紀錄並立即提交。持久化失敗時記錄技術日誌，之後由呼叫端接續處理業務例外。
    /// </summary>
    /// <typeparam name="TEntity">已登錄且實作 ABP 實體介面的實體類別。</typeparam>
    /// <param name="entity">具有穩定主鍵的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="exception">原業務例外。省略摘要時會儲存其類型名稱。</param>
    /// <param name="data">選填的可序列化附加資料。</param>
    /// <param name="summary">使用端明確指定且可顯示的摘要。</param>
    /// <param name="actor">未登入時用於顯示的操作者名稱。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>完成獨立寫入或技術日誌的工作。</returns>
    /// <exception cref="ArgumentNullException">實體或原業務例外為空。</exception>
    /// <exception cref="AbpValidationException">實體未登錄、名稱未定義或欄位超出限制。</exception>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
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
