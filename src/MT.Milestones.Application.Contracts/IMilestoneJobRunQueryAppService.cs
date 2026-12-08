using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;

namespace MT.Milestones;

/// <summary>供 ABP 同站頁面依目前租戶查閱排程選項、執行清單及單次時間軸。</summary>
[RemoteService(false)]
public interface IMilestoneJobRunQueryAppService : IApplicationService
{
    /// <summary>列出宿主登錄的排程選項。</summary>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>已登錄的排程，以顯示名稱及識別值排序。</returns>
    /// <exception cref="AbpAuthorizationException">目前使用者沒有排程執行查閱權限。</exception>
    Task<List<MilestoneJobOptionDto>> GetJobsAsync(CancellationToken cancellationToken = default);

    /// <summary>依開始時間由新到舊查閱排程的執行清單，支援狀態篩選和分頁。</summary>
    /// <param name="input">指定排程、狀態與分頁條件。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>符合條件的總筆數及本頁執行紀錄，未登錄排程會回傳空結果。</returns>
    /// <exception cref="AbpAuthorizationException">目前使用者沒有排程執行查閱權限。</exception>
    Task<PagedResultDto<MilestoneJobRunDto>> GetRunsAsync(
        MilestoneJobRunListInput input, CancellationToken cancellationToken = default);

    /// <summary>依實體類型、排程代碼和單次執行識別值查閱執行摘要與時間軸。</summary>
    /// <param name="input">排程與單次執行的三項識別值。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>執行摘要及時間由早到晚排列的里程碑，找不到紀錄時回傳空結果。</returns>
    /// <exception cref="AbpAuthorizationException">目前使用者沒有排程執行查閱權限。</exception>
    Task<MilestoneJobRunDetailDto> GetRunAsync(
        MilestoneJobRunTimelineInput input, CancellationToken cancellationToken = default);
}
