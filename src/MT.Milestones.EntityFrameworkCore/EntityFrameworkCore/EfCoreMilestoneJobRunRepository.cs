using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>直接在目前租戶的里程碑資料表執行排程分組、篩選及分頁。</summary>
/// <param name="dbContextProvider">解析目前工作單元的 EF Core 資料內容。</param>
/// <param name="currentTenant">辨識目前租戶，宿主只讀取宿主紀錄。</param>
internal sealed class EfCoreMilestoneJobRunRepository(
    IDbContextProvider<IMilestonesDbContext> dbContextProvider,
    ICurrentTenant currentTenant) : IMilestoneJobRunRepository
{
    /// <inheritdoc />
    public async Task<(long TotalCount, List<MilestoneJobRunSummary> Items)> GetRunsAsync(
        MilestoneJobRunDefinition definition,
        MilestoneJobRunStatus? status,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var milestones = await GetJobQueryAsync(definition.EntityType, definition.JobKey);
        var terminal = milestones.Where(row =>
            (row.Name == definition.CompletedEventName && row.Outcome == MilestoneOutcome.Success) ||
            (row.Name == definition.FailedEventName && row.Outcome == MilestoneOutcome.Failure));
        var runs = milestones.Where(row => row.Name == definition.StartedEventName)
            .GroupBy(row => row.EntityId)
            .Select(group => new { RunId = group.Key, StartedAt = group.Min(row => row.OccurredAt) })
            .Select(run => new
            {
                run.RunId,
                run.StartedAt,
                Status = terminal.Where(row => row.EntityId == run.RunId)
                    .OrderByDescending(row => row.OccurredAt)
                    .ThenByDescending(row => row.Id)
                    .Select(row => (MilestoneJobRunStatus?)(row.Outcome == MilestoneOutcome.Success
                        ? MilestoneJobRunStatus.Completed : MilestoneJobRunStatus.Failed))
                    .FirstOrDefault() ?? MilestoneJobRunStatus.Started
            });

        if (status is { } selectedStatus)
        {
            runs = runs.Where(run => run.Status == selectedStatus);
        }

        var totalCount = await runs.LongCountAsync(cancellationToken);
        var items = await runs.OrderByDescending(run => run.StartedAt)
            .ThenByDescending(run => run.RunId)
            .Skip(skipCount)
            .Take(maxResultCount)
            .Select(run => new MilestoneJobRunSummary(
                run.RunId,
                run.StartedAt,
                milestones.Where(row => row.EntityId == run.RunId).Max(row => row.OccurredAt),
                terminal.Where(row => row.EntityId == run.RunId).Max(row => (DateTime?)row.OccurredAt),
                run.Status,
                milestones.Where(row => row.EntityId == run.RunId)
                    .OrderByDescending(row => row.OccurredAt)
                    .ThenByDescending(row => row.Id)
                    .Select(row => row.Summary)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return (totalCount, items);
    }

    /// <inheritdoc />
    public async Task<List<Milestone>> GetRunTimelineAsync(
        string entityType, string jobKey, string runId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var milestones = await GetJobQueryAsync(entityType, jobKey);
        return await milestones.Where(row => row.EntityId == runId)
            .OrderBy(row => row.OccurredAt)
            .ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>建立以租戶、實體短名及排程代碼限定的唯讀查詢。</summary>
    /// <param name="entityType">已登錄的實體類型短名。</param>
    /// <param name="jobKey">固定排程代碼。</param>
    /// <returns>關閉變更追蹤並套用排程識別條件的查詢。</returns>
    private async Task<IQueryable<Milestone>> GetJobQueryAsync(string entityType, string jobKey)
    {
        var tenantId = currentTenant.Id;
        var database = await dbContextProvider.GetDbContextAsync();
        return database.Milestones.AsNoTracking().Where(row =>
            row.TenantId == tenantId && row.EntityType == entityType && row.BusinessKey == jobKey);
    }
}
