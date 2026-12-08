using System;
using System.Globalization;

namespace MT.Milestones.Web.Pages.Milestones.JobRuns;

/// <summary>提供排程清單與明細共用的選項值及時間格式。</summary>
public static class JobRunViewFormatting
{
    /// <summary>以類型與代碼共同識別排程，避免不同類型的同名排程衝突。</summary>
    /// <param name="job">已登錄的排程。</param>
    /// <returns>可放置於查詢字串並用於比對登錄資料的選項值。</returns>
    public static string GetJobValue(MilestoneJobOptionDto job) =>
        Uri.EscapeDataString(job.EntityType) + ":" + Uri.EscapeDataString(job.JobKey);

    /// <summary>以總時數、分鐘及秒數顯示本次執行時間。</summary>
    /// <param name="run">要顯示的執行紀錄。</param>
    /// <returns>有有效結束時間時回傳耗時，否則回傳空值。</returns>
    public static string? GetDuration(MilestoneJobRunDto run)
    {
        if (run.FinishedAt is not { } finishedAt || finishedAt < run.StartedAt)
        {
            return null;
        }

        var elapsed = finishedAt - run.StartedAt;
        return string.Create(CultureInfo.InvariantCulture, $"{(long)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}");
    }
}
