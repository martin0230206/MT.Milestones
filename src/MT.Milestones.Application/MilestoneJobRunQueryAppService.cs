using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MT.Milestones.Permissions;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Uow;

namespace MT.Milestones;

/// <summary>以獨立排程查閱權限提供 ABP 同站排程選項、執行摘要與時間軸。</summary>
/// <param name="options">宿主登錄的排程與明確事件定義。</param>
/// <param name="definitions">解析時間軸事件顯示名稱的服務。</param>
/// <param name="localizerFactory">提供目前語系排程名稱的服務。</param>
/// <param name="unitOfWorkManager">提供目前工作單元的服務。</param>
[Authorize(MilestonesPermissions.JobRuns.View)]
[RemoteService(false)]
public class MilestoneJobRunQueryAppService(
    IOptions<MilestoneOptions> options,
    IMilestoneDefinitionManager definitions,
    IStringLocalizerFactory localizerFactory,
    IUnitOfWorkManager unitOfWorkManager) : MilestonesAppService, IMilestoneJobRunQueryAppService
{
    /// <inheritdoc />
    public virtual Task<List<MilestoneJobOptionDto>> GetJobsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var jobs = options.Value.JobRuns.GetAll().Select(job => new MilestoneJobOptionDto
        {
            EntityType = job.EntityType,
            JobKey = job.JobKey,
            DisplayName = job.DisplayName?.Localize(localizerFactory).Value ?? job.JobKey
        }).OrderBy(job => job.DisplayName, StringComparer.CurrentCulture)
            .ThenBy(job => job.EntityType, StringComparer.Ordinal)
            .ThenBy(job => job.JobKey, StringComparer.Ordinal)
            .ToList();

        return Task.FromResult(jobs);
    }

    /// <inheritdoc />
    public virtual async Task<PagedResultDto<MilestoneJobRunDto>> GetRunsAsync(
        MilestoneJobRunListInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();
        var job = options.Value.JobRuns.Find(input.EntityType, input.JobKey);
        if (job is null)
        {
            return new PagedResultDto<MilestoneJobRunDto>(0, []);
        }

        using var query = unitOfWorkManager.Begin();
        var repository = LazyServiceProvider.LazyGetRequiredService<IMilestoneJobRunRepository>();
        var (totalCount, items) = await repository.GetRunsAsync(
            job, input.Status, input.SkipCount, input.MaxResultCount, cancellationToken);
        await query.CompleteAsync(cancellationToken);
        return new PagedResultDto<MilestoneJobRunDto>(totalCount, items.Select(item => MapRun(job, item)).ToList());
    }

    /// <inheritdoc />
    public virtual async Task<MilestoneJobRunDetailDto> GetRunAsync(
        MilestoneJobRunTimelineInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();
        var job = options.Value.JobRuns.Find(input.EntityType, input.JobKey);
        if (job is null)
        {
            return new MilestoneJobRunDetailDto();
        }

        using var query = unitOfWorkManager.Begin();
        var repository = LazyServiceProvider.LazyGetRequiredService<IMilestoneJobRunRepository>();
        var milestones = await repository.GetRunTimelineAsync(
            job.EntityType, job.JobKey, input.RunId, cancellationToken);
        await query.CompleteAsync(cancellationToken);

        var matching = milestones.Where(row => row.EntityType == job.EntityType
            && row.BusinessKey == job.JobKey && row.EntityId == input.RunId).ToList();
        var started = matching.FirstOrDefault(row => row.Name == job.StartedEventName);
        var result = new MilestoneJobRunDetailDto
        {
            Timeline = matching.Select(row => MilestoneTimelineMapping.Map(row, definitions)).ToList()
        };

        if (started is not null)
        {
            var latest = matching[^1];
            var terminal = matching.LastOrDefault(row =>
                (row.Name == job.CompletedEventName && row.Outcome == MilestoneOutcome.Success) ||
                (row.Name == job.FailedEventName && row.Outcome == MilestoneOutcome.Failure));
            var status = terminal?.Outcome switch
            {
                MilestoneOutcome.Success => MilestoneJobRunStatus.Completed,
                MilestoneOutcome.Failure => MilestoneJobRunStatus.Failed,
                _ => MilestoneJobRunStatus.Started
            };
            result.TerminalSummary = terminal?.Summary;
            result.Run = MapRun(job, new MilestoneJobRunSummary(
                input.RunId, started.OccurredAt, latest.OccurredAt, terminal?.OccurredAt, status, latest.Summary));
        }

        return result;
    }

    /// <summary>為執行摘要加入對應排程的識別欄位。</summary>
    /// <param name="job">排程的登錄定義。</param>
    /// <param name="run">由同一次執行的里程碑推導出的摘要。</param>
    /// <returns>供同站查閱的排程執行資料。</returns>
    private static MilestoneJobRunDto MapRun(MilestoneJobRunDefinition job, MilestoneJobRunSummary run)
    {
        return new MilestoneJobRunDto
        {
            EntityType = job.EntityType,
            JobKey = job.JobKey,
            RunId = run.RunId,
            StartedAt = run.StartedAt,
            LastActivityAt = run.LastActivityAt,
            FinishedAt = run.FinishedAt,
            Status = run.Status,
            LatestSummary = run.LatestSummary
        };
    }
}
