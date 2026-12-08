using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MT.Milestones.Permissions;

namespace MT.Milestones.Web.Pages.Milestones.JobRuns;

/// <summary>顯示目前租戶的排程執行紀錄並處理篩選與分頁。</summary>
/// <param name="queryAppService">排程選項及執行紀錄查詢服務。</param>
[Authorize(MilestonesPermissions.JobRuns.View)]
public class IndexModel(IMilestoneJobRunQueryAppService queryAppService) : MilestonesPageModel
{
    /// <summary>每頁可顯示的執行紀錄筆數。</summary>
    private const int PageSize = 20;

    /// <summary>目前排程的查詢選項值。</summary>
    public string? Job { get; private set; }

    /// <summary>目前狀態篩選，空值代表全部。</summary>
    public MilestoneJobRunStatus? Status { get; private set; }

    /// <summary>目前頁碼，從 1 開始。</summary>
    public int PageNumber { get; private set; } = 1;

    /// <summary>目前條件下的有效頁數。</summary>
    public int PageCount { get; private set; } = 1;

    /// <summary>符合查詢條件的紀錄總數。</summary>
    public long TotalCount { get; private set; }

    /// <summary>目前已登錄的排程選項。</summary>
    public IReadOnlyList<SelectListItem> JobOptions { get; private set; } = [];

    /// <summary>本頁顯示的實際執行紀錄。</summary>
    public IReadOnlyList<MilestoneJobRunDto> Runs { get; private set; } = [];

    /// <summary>載入排程與指定頁面。未指定排程時採用第一個選項。</summary>
    /// <param name="job">由實體類型與代碼組成的排程選項值。</param>
    /// <param name="status">選填的執行狀態。</param>
    /// <param name="pageNumber">從 1 開始的頁碼。</param>
    /// <param name="cancellationToken">目前 HTTP 請求的取消權杖。</param>
    /// <returns>查詢頁面，或在要求的頁面不存在時導向最後一頁。</returns>
    /// <exception cref="OperationCanceledException">讀取排程或紀錄時收到取消訊號。</exception>
    public async Task<IActionResult> OnGetAsync(
        string? job, MilestoneJobRunStatus? status, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        var jobs = await queryAppService.GetJobsAsync(cancellationToken);
        JobOptions = jobs.Select(item => new SelectListItem(item.DisplayName, JobRunViewFormatting.GetJobValue(item))).ToArray();
        Job = job ?? JobOptions.FirstOrDefault()?.Value;
        Status = status;

        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, L["JobRunsPage:InvalidFilters"]);
            return Page();
        }

        var selected = jobs.FirstOrDefault(item => JobRunViewFormatting.GetJobValue(item) == Job);
        if (selected is null)
        {
            if (jobs.Count > 0)
            {
                ModelState.AddModelError(string.Empty, L["JobRunsPage:InvalidJob"]);
            }

            return Page();
        }

        PageNumber = Math.Clamp(pageNumber, 1, int.MaxValue / PageSize);
        var result = await queryAppService.GetRunsAsync(new MilestoneJobRunListInput
        {
            EntityType = selected.EntityType,
            JobKey = selected.JobKey,
            Status = status,
            SkipCount = (PageNumber - 1) * PageSize,
            MaxResultCount = PageSize
        }, cancellationToken);
        TotalCount = result.TotalCount;
        PageCount = (int)Math.Min(1 + (Math.Max(1, TotalCount) - 1) / PageSize, int.MaxValue / PageSize);
        if (PageNumber > PageCount)
        {
            return RedirectToPage("/Milestones/JobRuns/Index", new { job = Job, status = Status, pageNumber = PageCount });
        }

        Runs = result.Items;
        return Page();
    }
}
