using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace MT.Milestones;

/// <summary>驗證查閱條件，並在目前或臨時建立的工作單元查詢資料。</summary>
/// <param name="repository">提供目前租戶紀錄的儲存服務。</param>
/// <param name="unitOfWorkManager">提供工作單元的服務。</param>
internal sealed class MilestoneReader(
    IMilestoneRepository repository,
    IUnitOfWorkManager unitOfWorkManager) : IMilestoneReader
{
    /// <inheritdoc />
    public Task<List<string>> GetRecordedEntityTypesAsync(CancellationToken cancellationToken = default)
    {
        return ReadAsync(repository.GetRecordedEntityTypesAsync, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Milestone>> GetTimelineAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default)
    {
        MilestoneInput.Required(entityType, MilestoneConsts.MaxEntityTypeLength, nameof(entityType));
        MilestoneInput.Required(entityId, MilestoneConsts.MaxEntityIdLength, nameof(entityId));
        return ReadAsync(
            token => repository.GetTimelineAsync(entityType, entityId, token), cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Milestone>> GetTimelineByBusinessKeyAsync(
        string entityType,
        string businessKey,
        CancellationToken cancellationToken = default)
    {
        MilestoneInput.Required(entityType, MilestoneConsts.MaxEntityTypeLength, nameof(entityType));
        MilestoneInput.Required(businessKey, MilestoneConsts.MaxBusinessKeyLength, nameof(businessKey));
        return ReadAsync(
            token => repository.GetTimelineByBusinessKeyAsync(entityType, businessKey, token), cancellationToken);
    }

    /// <summary>在 ABP 工作單元中執行並完成一個唯讀查詢。</summary>
    /// <typeparam name="T">查詢所回傳的型別。</typeparam>
    /// <param name="query">要執行的查詢。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>查詢結果。</returns>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    private async Task<T> ReadAsync<T>(Func<CancellationToken, Task<T>> query, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var unitOfWork = unitOfWorkManager.Begin();
        var result = await query(cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        return result;
    }
}
