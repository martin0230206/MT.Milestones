using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MT.Milestones.Permissions;

namespace MT.Milestones.Web.Pages.Milestones.JobRuns;

/// <summary>顯示單次排程的結果及時間軸，並保留原清單查詢。</summary>
/// <param name="queryAppService">排程選項及執行明細查詢服務。</param>
[Authorize(MilestonesPermissions.JobRuns.View)]
public class DetailsModel(IMilestoneJobRunQueryAppService queryAppService) : MilestonesPageModel
{
    /// <summary>原清單選擇的排程識別。</summary>
    public string? Job { get; private set; }

    /// <summary>原清單的狀態篩選。</summary>
    public MilestoneJobRunStatus? Status { get; private set; }

    /// <summary>原清單頁碼，從 1 開始。</summary>
    public int PageNumber { get; private set; } = 1;

    /// <summary>目前執行所屬的排程。</summary>
    public MilestoneJobOptionDto? SelectedJob { get; private set; }

    /// <summary>目前執行的結果與時間軸。</summary>
    public MilestoneJobRunDetailDto? Details { get; private set; }

    /// <summary>驗證排程選項並查詢指定的執行明細。</summary>
    /// <param name="job">由類型與代碼組成的排程選項值。</param>
    /// <param name="runId">要查閱的執行識別碼。</param>
    /// <param name="status">返回時要保留的狀態篩選。</param>
    /// <param name="pageNumber">返回時要保留的頁碼。</param>
    /// <param name="cancellationToken">目前 HTTP 請求的取消權杖。</param>
    /// <returns>執行明細頁。查無排程或執行時顯示空狀態。</returns>
    /// <exception cref="OperationCanceledException">讀取排程選項或明細時收到取消訊號。</exception>
    public async Task<IActionResult> OnGetAsync(
        string? job, string? runId, MilestoneJobRunStatus? status, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        Job = job;
        Status = status;
        PageNumber = Math.Max(1, pageNumber);
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(job) || string.IsNullOrWhiteSpace(runId) ||
            runId.Length > MilestoneConsts.MaxEntityIdLength)
        {
            return Page();
        }

        var jobs = await queryAppService.GetJobsAsync(cancellationToken);
        SelectedJob = jobs.FirstOrDefault(item => JobRunViewFormatting.GetJobValue(item) == job);
        if (SelectedJob is null)
        {
            return Page();
        }

        Details = await queryAppService.GetRunAsync(new MilestoneJobRunTimelineInput
        {
            EntityType = SelectedJob.EntityType,
            JobKey = SelectedJob.JobKey,
            RunId = runId
        }, cancellationToken);
        return Page();
    }
}
