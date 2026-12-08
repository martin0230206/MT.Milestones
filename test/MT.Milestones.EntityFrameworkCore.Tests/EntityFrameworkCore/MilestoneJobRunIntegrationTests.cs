using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using MT.Milestones.Permissions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Xunit;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>透過套件記錄服務及真實 ABP SQLite 查詢驗證排程執行摘要。</summary>
public sealed class MilestoneJobRunIntegrationTests : MilestonesEntityFrameworkCoreTestBase
{
    /// <summary>使用既有公開記錄服務寫入測試事件。</summary>
    private IMilestoneRecorder Recorder => GetRequiredService<IMilestoneRecorder>();

    /// <summary>取得受獨立權限保護的排程查閱服務。</summary>
    private IMilestoneJobRunQueryAppService Jobs => GetRequiredService<IMilestoneJobRunQueryAppService>();

    /// <summary>確認狀態篩選與分頁以明確終態為準，並保留最後活動與結束時間。</summary>
    /// <returns>完成實際 SQLite 記錄及查閱斷言的工作。</returns>
    [Fact]
    public async Task ListsAndFiltersRunsByRegisteredEvents()
    {
        var complete = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);
        var failed = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);
        var open = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);
        var orphan = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);

        await StartAsync(complete);
        await Recorder.RecordAsync(complete, MilestoneTestJobRun.Completed, summary: "匯入已完成。");
        await Recorder.RecordAsync(complete, MilestoneTestJobRun.Step, summary: "已清理暫存資料。");
        await StartAsync(failed);
        await Recorder.RecordFailureAsync(
            failed, MilestoneTestJobRun.Failed, new TimeoutException(), summary: "ERP 回應逾時。");
        await Recorder.RecordAsync(failed, MilestoneTestJobRun.Step, summary: "逾時後已釋放資源。");
        await StartAsync(open);
        await Recorder.RecordFailureAsync(open, MilestoneTestJobRun.Step, new TimeoutException());
        await Recorder.RecordAsync(open, MilestoneTestJobRun.Step, summary: "已重試部分步驟。");
        await Recorder.RecordAsync(open, MilestoneTestJobRun.Completed, outcome: MilestoneOutcome.Information);
        await Recorder.RecordAsync(orphan, MilestoneTestJobRun.Step);

        using var principal = ChangePrincipal(MilestoneTestPermissionStore.JobReaderRole);
        var choices = await Jobs.GetJobsAsync();
        Assert.Equal(2, choices.Count);
        Assert.Equal("ERP 匯入", Assert.Single(choices, choice => choice.JobKey == MilestoneTestJobRun.Import).DisplayName);

        var input = new MilestoneJobRunListInput
        {
            EntityType = MilestoneTestJobRun.EntityType, JobKey = MilestoneTestJobRun.Import, MaxResultCount = 2
        };
        var firstPage = await Jobs.GetRunsAsync(input);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.Items.Count);
        input.SkipCount = 2;
        var nextPage = await Jobs.GetRunsAsync(input);
        var all = firstPage.Items.Concat(nextPage.Items).ToArray();
        Assert.Equal(3, all.Select(run => run.RunId).Distinct().Count());
        Assert.Equal(all.OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.RunId), all);

        input.SkipCount = 0;
        input.Status = MilestoneJobRunStatus.Started;
        var openPage = await Jobs.GetRunsAsync(input);
        Assert.Equal(1, openPage.TotalCount);
        var openItem = Assert.Single(openPage.Items);
        Assert.Equal(open.Id.ToString("D"), openItem.RunId);
        Assert.Null(openItem.FinishedAt);

        input.Status = MilestoneJobRunStatus.Failed;
        var failedPage = await Jobs.GetRunsAsync(input);
        Assert.Equal(1, failedPage.TotalCount);
        Assert.Equal(failed.Id.ToString("D"), Assert.Single(failedPage.Items).RunId);
        var failedDetail = await Jobs.GetRunAsync(DetailInput(failed));
        Assert.Equal("ERP 回應逾時。", failedDetail.TerminalSummary);
        Assert.Equal("逾時後已釋放資源。", failedDetail.Run!.LatestSummary);

        input.Status = MilestoneJobRunStatus.Completed;
        var completePage = await Jobs.GetRunsAsync(input);
        Assert.Equal(1, completePage.TotalCount);
        var completeItem = Assert.Single(completePage.Items);
        Assert.Equal(complete.Id.ToString("D"), completeItem.RunId);
        Assert.Equal("已清理暫存資料。", completeItem.LatestSummary);

        var detail = await Jobs.GetRunAsync(DetailInput(complete));
        Assert.Equal(3, detail.Timeline.Count);
        var completedAt = Assert.Single(detail.Timeline, row => row.Name == MilestoneTestJobRun.Completed).OccurredAt;
        Assert.Equal(completedAt, completeItem.FinishedAt);
        Assert.Equal(completedAt, detail.Run!.FinishedAt);
        Assert.Equal(detail.Timeline[^1].OccurredAt, detail.Run.LastActivityAt);
        Assert.Equal(completeItem.Status, detail.Run.Status);
        Assert.Equal(completeItem.LatestSummary, detail.Run.LatestSummary);

        var orphanDetail = await Jobs.GetRunAsync(DetailInput(orphan));
        Assert.Null(orphanDetail.Run);
        Assert.Single(orphanDetail.Timeline);
    }

    /// <summary>相同實體識別值可分屬不同排程及租戶，查閱時只回傳指定範圍。</summary>
    /// <returns>完成租戶、排程與執行三重範圍驗證的工作。</returns>
    [Fact]
    public async Task SeparatesSchedulesAndTenantsByTheCompleteRunIdentity()
    {
        var currentTenant = GetRequiredService<ICurrentTenant>();
        var firstTenant = Guid.NewGuid();
        var secondTenant = Guid.NewGuid();
        var runId = Guid.NewGuid();
        var import = new MilestoneTestJobRun(runId, MilestoneTestJobRun.Import);
        var export = new MilestoneTestJobRun(runId, MilestoneTestJobRun.Export);
        var otherTenantRun = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);

        using (currentTenant.Change(firstTenant))
        {
            await StartAsync(import, "第一租戶的匯入");
            await StartAsync(export, "第一租戶的匯出");
            await Recorder.RecordAsync(export, MilestoneTestJobRun.Completed);
        }

        using (currentTenant.Change(secondTenant))
        {
            await StartAsync(import, "第二租戶的匯入");
            await Recorder.RecordFailureAsync(import, MilestoneTestJobRun.Failed, new TimeoutException());
            await StartAsync(otherTenantRun);
        }

        using var principal = ChangePrincipal(MilestoneTestPermissionStore.JobReaderRole);
        var list = new MilestoneJobRunListInput
        {
            EntityType = MilestoneTestJobRun.EntityType, JobKey = MilestoneTestJobRun.Import
        };
        Assert.Empty((await Jobs.GetRunsAsync(list)).Items);
        Assert.Empty((await Jobs.GetRunAsync(DetailInput(import))).Timeline);

        using (currentTenant.Change(firstTenant))
        {
            var imports = await Jobs.GetRunsAsync(list);
            Assert.Equal(1, imports.TotalCount);
            Assert.Equal(MilestoneJobRunStatus.Started, Assert.Single(imports.Items).Status);
            var importDetail = await Jobs.GetRunAsync(DetailInput(import));
            Assert.Equal("第一租戶的匯入", Assert.Single(importDetail.Timeline).Summary);
            Assert.Empty((await Jobs.GetRunAsync(DetailInput(otherTenantRun))).Timeline);

            list.JobKey = MilestoneTestJobRun.Export;
            var exports = await Jobs.GetRunsAsync(list);
            Assert.Equal(MilestoneJobRunStatus.Completed, Assert.Single(exports.Items).Status);
            Assert.Equal(2, (await Jobs.GetRunAsync(DetailInput(export))).Timeline.Count);

            list.JobKey = "UNKNOWN";
            Assert.Equal(0, (await Jobs.GetRunsAsync(list)).TotalCount);
        }

        using (currentTenant.Change(secondTenant))
        {
            var importDetail = await Jobs.GetRunAsync(DetailInput(import));
            Assert.Equal("第二租戶的匯入", importDetail.Timeline[0].Summary);
            Assert.Equal(MilestoneJobRunStatus.Failed, importDetail.Run!.Status);
        }
    }

    /// <summary>排程與業務查閱需各自授權，業務查閱無法依排程代碼或執行識別值繞讀。</summary>
    /// <returns>完成 ABP 權限定義及實際授權驗證的工作。</returns>
    [Fact]
    public async Task RequiresIndependentPermissionsAndHidesReservedEntityTypes()
    {
        var run = new MilestoneTestJobRun(Guid.NewGuid(), MilestoneTestJobRun.Import);
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-JOB-CHECK");
        await StartAsync(run);
        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported);
        var archived = new MilestoneTestArchivedJobRun(Guid.NewGuid());
        await Recorder.RecordAsync(archived, MilestoneTestJobRun.Started, outcome: MilestoneOutcome.Information);

        var businessQuery = GetRequiredService<IMilestoneQueryAppService>();
        var definitions = GetRequiredService<IPermissionDefinitionManager>();
        Assert.NotNull(await definitions.GetOrNullAsync(MilestonesPermissions.JobRuns.View));

        using (ChangePrincipal(MilestoneTestPermissionStore.GrantedRole))
        {
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => Jobs.GetJobsAsync());
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => Jobs.GetRunsAsync(new MilestoneJobRunListInput
            {
                EntityType = MilestoneTestJobRun.EntityType, JobKey = MilestoneTestJobRun.Import
            }));
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => Jobs.GetRunAsync(DetailInput(run)));

            Assert.Equal([MilestoneTestDefinitionProvider.EntityType], await businessQuery.GetEntityTypesAsync());
            Assert.Single(await businessQuery.GetTimelineAsync(new MilestoneTimelineInput
            {
                EntityType = MilestoneTestDefinitionProvider.EntityType, Value = order.Number, UseBusinessKey = true
            }));
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => businessQuery.GetTimelineAsync(
                new MilestoneTimelineInput
                {
                    EntityType = MilestoneTestJobRun.EntityType.ToLowerInvariant(), Value = run.Id.ToString("D")
                }));
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => businessQuery.GetTimelineAsync(
                new MilestoneTimelineInput
                {
                    EntityType = MilestoneTestJobRun.EntityType, Value = run.JobKey, UseBusinessKey = true
                }));
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => businessQuery.GetTimelineAsync(
                new MilestoneTimelineInput
                {
                    EntityType = MilestoneTestArchivedJobRun.EntityType, Value = archived.Id.ToString("D")
                }));
        }

        using (ChangePrincipal(MilestoneTestPermissionStore.JobReaderRole))
        {
            Assert.Single((await Jobs.GetRunAsync(DetailInput(run))).Timeline);
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => businessQuery.GetEntityTypesAsync());
        }
    }

    /// <summary>寫入測試排程已明確開始的里程碑。</summary>
    /// <param name="run">單次排程執行。</param>
    /// <param name="summary">可用來區分查詢結果的摘要。</param>
    /// <returns>等候開始事件持久化的工作。</returns>
    private Task StartAsync(MilestoneTestJobRun run, string? summary = null) =>
        Recorder.RecordAsync(run, MilestoneTestJobRun.Started, summary: summary, outcome: MilestoneOutcome.Information);

    /// <summary>建立供 ABP 授權判斷使用的測試角色範圍。</summary>
    /// <param name="role">要驗證的角色。</param>
    /// <returns>釋放時還原目前身分的範圍。</returns>
    private IDisposable ChangePrincipal(string role)
    {
        var claims = new[]
        {
            new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString("D")),
            new Claim(AbpClaimTypes.Role, role)
        };
        return GetRequiredService<ICurrentPrincipalAccessor>().Change(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "MilestoneJobRunTest")));
    }

    /// <summary>建立依指定執行查閱明細的輸入。</summary>
    /// <param name="run">欲查閱的測試排程執行。</param>
    /// <returns>由排程短名、代碼與執行識別值組成的查詢條件。</returns>
    private static MilestoneJobRunTimelineInput DetailInput(MilestoneTestJobRun run) => new()
    {
        EntityType = MilestoneTestJobRun.EntityType,
        JobKey = run.JobKey,
        RunId = run.Id.ToString("D")
    };
}

/// <summary>測試同一實體類型管理多支排程及多次執行。</summary>
/// <param name="id">單次執行識別碼。</param>
/// <param name="jobKey">固定排程代碼。</param>
internal sealed class MilestoneTestJobRun(Guid id, string jobKey) : Entity<Guid>(id)
{
    /// <summary>提供測試排程共用的實體短名。</summary>
    internal const string EntityType = MilestoneJobRunRegistry.EntityTypePrefix + "Tests";

    /// <summary>提供匯入排程使用的固定代碼。</summary>
    internal const string Import = "ERP-IMPORT";

    /// <summary>提供匯出排程使用的固定代碼。</summary>
    internal const string Export = "ERP-EXPORT";

    /// <summary>提供明確開始事件。</summary>
    internal const string Started = "RunStarted";

    /// <summary>提供明確正常結束事件。</summary>
    internal const string Completed = "RunCompleted";

    /// <summary>提供明確失敗結束事件。</summary>
    internal const string Failed = "RunFailed";

    /// <summary>提供只影響單一步驟的中間事件。</summary>
    internal const string Step = "ProcessStep";

    /// <summary>取得映射為里程碑業務單號的排程代碼。</summary>
    internal string JobKey { get; } = jobKey;
}

/// <summary>表示有歷史里程碑但尚未登錄查閱規則的排程類型。</summary>
/// <param name="id">歷史單次執行識別碼。</param>
internal sealed class MilestoneTestArchivedJobRun(Guid id) : Entity<Guid>(id)
{
    /// <summary>未登錄仍受排程專用權限保護的實體短名。</summary>
    internal const string EntityType = MilestoneJobRunRegistry.EntityTypePrefix + "Archived";
}
