using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;

namespace MT.Milestones;

/// <summary>供獲授權的同站後台查閱目前租戶中的里程碑。</summary>
[RemoteService(false)]
public interface IMilestoneQueryAppService : IApplicationService
{
    /// <summary>列出已登錄與目前租戶有歷程的業務實體類型，排程保留型別由獨立介面提供。</summary>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>依短名排序的實體類型，可能為空。</returns>
    /// <exception cref="AbpAuthorizationException">目前使用者沒有查閱里程碑權限。</exception>
    Task<List<string>> GetEntityTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>依實體類型與單據識別值查詢目前租戶的時間軸。</summary>
    /// <param name="input">包含實體短名、查詢值與查詢方式的輸入。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>依時間及識別碼排序的時間軸，可能為空。</returns>
    /// <exception cref="AbpAuthorizationException">目前使用者沒有查閱里程碑權限，或查詢排程專用的保留型別。</exception>
    /// <exception cref="Volo.Abp.Validation.AbpValidationException">實體類型或查詢值不符限制。</exception>
    Task<List<MilestoneTimelineItemDto>> GetTimelineAsync(
        MilestoneTimelineInput input,
        CancellationToken cancellationToken = default);
}
