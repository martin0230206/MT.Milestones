using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>提供目前租戶里程碑的領域層唯讀查詢。</summary>
public interface IMilestoneReader
{
    /// <summary>列出目前租戶曾經記錄的實體類型。</summary>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>去重後的實體類型短名。</returns>
    Task<List<string>> GetRecordedEntityTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>依實體類型與識別值查閱目前租戶的時間軸。</summary>
    /// <param name="entityType">實體類型短名。</param>
    /// <param name="entityId">依里程碑格式保存的實體識別值。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>依發生時間與里程碑識別碼排序的紀錄。</returns>
    /// <exception cref="AbpValidationException">實體類型或識別值未填或過長。</exception>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    Task<List<Milestone>> GetTimelineAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default);

    /// <summary>依實體類型與業務單號查閱目前租戶的時間軸。</summary>
    /// <param name="entityType">實體類型短名。</param>
    /// <param name="businessKey">要查詢的業務單號。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>依發生時間與里程碑識別碼排序的紀錄。</returns>
    /// <exception cref="AbpValidationException">實體類型或業務單號未填或過長。</exception>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    Task<List<Milestone>> GetTimelineByBusinessKeyAsync(
        string entityType,
        string businessKey,
        CancellationToken cancellationToken = default);
}
