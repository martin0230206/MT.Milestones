using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MT.Milestones.Permissions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Volo.Abp.Validation;
using Xunit;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>以實際 SQLite 資料庫與 ABP 工作單元驗證里程碑行為。</summary>
public sealed class MilestoneIntegrationTests : MilestonesEntityFrameworkCoreTestBase
{
    /// <summary>取得目前 ABP 應用程式的工作單元服務。</summary>
    private IUnitOfWorkManager UnitOfWork => GetRequiredService<IUnitOfWorkManager>();

    /// <summary>取得真實的里程碑追加入口。</summary>
    private IMilestoneRecorder Recorder => GetRequiredService<IMilestoneRecorder>();

    /// <summary>取得目前租戶的里程碑查詢入口。</summary>
    private IMilestoneReader Reader => GetRequiredService<IMilestoneReader>();

    /// <summary>宿主可指定自己的前綴及 schema，預設使用獨立的 Milestones schema。</summary>
    [Fact]
    public void ConfiguresDefaultAndOverriddenSchema()
    {
        var defaults = new ModelBuilder();
        defaults.ConfigureMilestones();
        var defaultEntity = defaults.Model.FindEntityType(typeof(Milestone))!;
        Assert.Equal("Milestones", defaultEntity.GetTableName());
        Assert.Equal("Milestones", defaultEntity.GetSchema());

        var custom = new ModelBuilder();
        custom.ConfigureMilestones(tablePrefix: "Test", schema: "History");
        var customEntity = custom.Model.FindEntityType(typeof(Milestone))!;
        Assert.Equal("TestMilestones", customEntity.GetTableName());
        Assert.Equal("History", customEntity.GetSchema());
    }

    /// <summary>成功紀錄會等待業務交易提交，回滾後不留下成功紀錄。</summary>
    [Fact]
    public async Task SkipsSuccessfulMilestoneWhenBusinessOrderRollsBack()
    {
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-101");
        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            var database = await GetDbContextAsync();
            database.Orders.Add(order);
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported);
            await transaction.SaveChangesAsync();

            Assert.NotNull(database.Database.CurrentTransaction);
            Assert.True(await database.Orders.AnyAsync(row => row.Id == order.Id));
            Assert.Empty(await database.Milestones.ToListAsync());
            await transaction.RollbackAsync();
        }

        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        using var lookup = UnitOfWork.Begin(requiresNew: true);
        Assert.False(await (await GetDbContextAsync()).Orders.AnyAsync(row => row.Id == order.Id));
        await lookup.CompleteAsync();
    }

    /// <summary>獨立交易已保存失敗紀錄，外層執行業務寫入後回滾仍保留該筆紀錄。</summary>
    [Fact]
    public async Task PersistsFailedMilestoneIndependentlyFromBusinessRollback()
    {
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-102");
        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            await Recorder.RecordFailureAsync(order, MilestoneTestDefinitionProvider.Failed,
                new TimeoutException("不應顯示的內部錯誤。"));

            var database = await GetDbContextAsync();
            database.Orders.Add(order);
            await transaction.SaveChangesAsync();
            Assert.True(await database.Orders.AnyAsync(row => row.Id == order.Id));
            await transaction.RollbackAsync();
        }

        var row = Assert.Single(await Reader.GetTimelineAsync(
            MilestoneTestDefinitionProvider.EntityType, MilestoneEntityId.Format(order)));
        Assert.Equal(MilestoneOutcome.Failure, row.Outcome);
        Assert.Equal(nameof(TimeoutException), row.Summary);

        using var lookup = UnitOfWork.Begin(requiresNew: true);
        Assert.False(await (await GetDbContextAsync()).Orders.AnyAsync(item => item.Id == order.Id));
        await lookup.CompleteAsync();
    }

    /// <summary>里程碑真正落地失敗時，呼叫端依然可拋出原業務例外。</summary>
    [Fact]
    public async Task PreservesOriginalExceptionWhenDatabaseRejectsFailureInsert()
    {
        var logs = AddRecordingLogs();
        await RejectMilestoneInsertsAsync();

        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-103");
        var original = new TimeoutException("廠商逾時。");
        var thrown = await Assert.ThrowsAsync<TimeoutException>(async () =>
        {
            try
            {
                throw original;
            }
            catch (TimeoutException exception)
            {
                await Recorder.RecordFailureAsync(order, MilestoneTestDefinitionProvider.Failed, exception);
                throw;
            }
        });

        Assert.Same(original, thrown);
        Assert.IsType<DbUpdateException>(Assert.Single(logs.Errors));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>名稱、資料大小與序列化錯誤由套件記入技術日誌。</summary>
    [Fact]
    public async Task LogsInvalidNamesAndUnserializableDataWithoutThrowing()
    {
        var logs = AddRecordingLogs();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-104");
        var names = GetRequiredService<IMilestoneDefinitionManager>().GetNames(MilestoneTestDefinitionProvider.EntityType);
        Assert.Equal(
            [
                MilestoneTestDefinitionProvider.Failed,
                MilestoneTestDefinitionProvider.Imported,
                MilestoneTestDefinitionProvider.Rejected,
                MilestoneTestDefinitionProvider.Retried
            ],
            names);

        await Recorder.RecordAsync(order, "Undeclared");
        await Recorder.RecordFailureAsync(order, "Undeclared", new TimeoutException());
        await Recorder.RecordFailureAsync(order, MilestoneTestDefinitionProvider.Failed,
            new TimeoutException(), data: new string('甲', MilestoneConsts.MaxDataUtf8Bytes));
        var cycle = new List<object>();
        cycle.Add(cycle);
        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported, data: cycle);

        Assert.Equal(4, logs.Errors.Count);
        Assert.All(logs.Errors, error => Assert.IsType<AbpValidationException>(error));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>以目前租戶查閱相同主鍵與單號，兩種結果均依時間及紀錄識別碼排序。</summary>
    [Fact]
    public async Task ReadsTheSameOrderedTimelineByNumberAndIdOnlyWithinCurrentTenant()
    {
        var tenant = GetRequiredService<ICurrentTenant>();
        var tenantId = Guid.NewGuid();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-105");

        using (tenant.Change(tenantId))
        {
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported);
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Retried);
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Retried, outcome: MilestoneOutcome.Information);

            using var setup = UnitOfWork.Begin(requiresNew: true);
            var database = await GetDbContextAsync();
            await database.Milestones.Where(item => item.Name == MilestoneTestDefinitionProvider.Imported)
                .ExecuteUpdateAsync(setter => setter.SetProperty(item => item.OccurredAt, new DateTime(2030, 1, 2)));
            await database.Milestones.Where(item => item.Name == MilestoneTestDefinitionProvider.Retried)
                .ExecuteUpdateAsync(setter => setter.SetProperty(item => item.OccurredAt, new DateTime(2030, 1, 1)));
            await setup.CompleteAsync();
        }

        using (tenant.Change(Guid.NewGuid()))
        {
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported, summary: "其他租戶");
        }

        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported, summary: "宿主");

        using (tenant.Change(tenantId))
        {
            var byNumber = await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number);
            var byId = await Reader.GetTimelineAsync(MilestoneTestDefinitionProvider.EntityType, MilestoneEntityId.Format(order));
            Assert.Equal(3, byNumber.Count);
            Assert.All(byNumber, row => Assert.Equal(tenantId, row.TenantId));
            Assert.Equal(byNumber.Select(row => row.Id), byId.Select(row => row.Id));
            Assert.Equal(
                [MilestoneTestDefinitionProvider.Retried, MilestoneTestDefinitionProvider.Retried, MilestoneTestDefinitionProvider.Imported],
                byNumber.Select(row => row.Name));
            Assert.Equal(byNumber.OrderBy(row => row.OccurredAt).ThenBy(row => row.Id).Select(row => row.Id),
                byNumber.Select(row => row.Id));
        }

        var hostRow = Assert.Single(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        Assert.Null(hostRow.TenantId);
        Assert.Equal("宿主", hostRow.Summary);
    }

    /// <summary>授權查詢可讀取目前租戶的歷史定義；未授權的使用者無法查閱類型或紀錄。</summary>
    [Fact]
    public async Task ProtectsBothApplicationQueriesAndShowsOnlyHistoricalTypesOfCurrentTenant()
    {
        var query = GetRequiredService<IMilestoneQueryAppService>();
        var principal = GetRequiredService<ICurrentPrincipalAccessor>();
        var tenant = GetRequiredService<ICurrentTenant>();
        var definitionManager = GetRequiredService<IPermissionDefinitionManager>();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-106");
        var input = new MilestoneTimelineInput { EntityType = "LegacyOrder", Value = order.Number, UseBusinessKey = true };
        Assert.NotNull(await definitionManager.GetOrNullAsync(MilestonesPermissions.View));

        using (principal.Change(CreatePrincipal("regular-user")))
        {
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => query.GetEntityTypesAsync());
            await Assert.ThrowsAsync<AbpAuthorizationException>(() => query.GetTimelineAsync(input));
        }

        var tenantId = Guid.NewGuid();
        using (tenant.Change(tenantId))
        {
            await RecordHistoryAsync(order, "LegacyOrder", "PreviouslyKnown");
        }

        using (tenant.Change(Guid.NewGuid()))
        {
            await RecordHistoryAsync(order, "OtherTenantOnly", "PreviouslyKnown");
        }

        using (tenant.Change(tenantId))
        using (principal.Change(CreatePrincipal(MilestoneTestPermissionStore.GrantedRole)))
        {
            Assert.Equal(["LegacyOrder", MilestoneTestDefinitionProvider.EntityType], await query.GetEntityTypesAsync());
            var row = Assert.Single(await query.GetTimelineAsync(input));
            Assert.Equal("PreviouslyKnown", row.DisplayName);
            Assert.Equal(order.Number, row.BusinessKey);
            await Assert.ThrowsAsync<AbpValidationException>(() =>
                query.GetTimelineAsync(new MilestoneTimelineInput { EntityType = string.Empty, Value = order.Number }));
        }
    }

    /// <summary>拒絕無須例外即可保存，唯讀後台只會讀取拒絕的結構化明細。</summary>
    [Fact]
    public async Task RecordsRejectionWithOptionalDetailsWithoutExposingPreviousData()
    {
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-107");
        var sourceTime = new DateTimeOffset(2026, 12, 4, 10, 30, 0, TimeSpan.FromHours(8));
        var legacyData = new
        {
            Version = 1,
            ReasonCode = "PREVIOUS_DATA",
            Details = new { ResponseId = "previous-response" }
        };

        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported, data: legacyData);
        await Recorder.RecordAsync(
            order, MilestoneTestDefinitionProvider.Retried, data: legacyData, outcome: MilestoneOutcome.Information);
        await Recorder.RecordFailureAsync(
            order, MilestoneTestDefinitionProvider.Failed, new TimeoutException(), data: legacyData);
        await Recorder.RecordRejectionAsync(order, MilestoneTestDefinitionProvider.Rejected,
            "PRICE_MISMATCH", "供應商拒絕目前價格。",
            new MilestoneRejectionDetails
            {
                HttpStatusCode = 422,
                ResponseId = "response-01",
                OperationId = "operation-02",
                AttemptId = "attempt-03",
                SourceOccurredAt = sourceTime
            });
        await Recorder.RecordRejectionAsync(
            order, MilestoneTestDefinitionProvider.Rejected, "NOT_ACCEPTED", "來源拒絕這張單。");

        var query = GetRequiredService<IMilestoneQueryAppService>();
        var principal = GetRequiredService<ICurrentPrincipalAccessor>();
        using var authorized = principal.Change(CreatePrincipal(MilestoneTestPermissionStore.GrantedRole));
        var rows = await query.GetTimelineAsync(new MilestoneTimelineInput
        {
            EntityType = MilestoneTestDefinitionProvider.EntityType,
            Value = order.Number,
            UseBusinessKey = true
        });

        Assert.Equal(5, rows.Count);
        var rejection = Assert.Single(rows, row => row.ReasonCode == "PRICE_MISMATCH");
        Assert.Equal(MilestoneOutcome.Rejected, rejection.Outcome);
        Assert.Equal("供應商拒絕目前價格。", rejection.Summary);
        var details = Assert.IsType<MilestoneRejectionDetails>(rejection.RejectionDetails);
        Assert.Equal(422, details.HttpStatusCode);
        Assert.Equal("response-01", details.ResponseId);
        Assert.Equal("operation-02", details.OperationId);
        Assert.Equal("attempt-03", details.AttemptId);
        var actualTime = Assert.IsType<DateTimeOffset>(details.SourceOccurredAt);
        Assert.Equal(sourceTime, actualTime);
        Assert.Equal(sourceTime.Offset, actualTime.Offset);

        var withoutDetails = Assert.Single(rows, row => row.ReasonCode == "NOT_ACCEPTED");
        Assert.Equal(MilestoneOutcome.Rejected, withoutDetails.Outcome);
        Assert.Null(withoutDetails.RejectionDetails);

        Assert.All(rows.Where(row => row.Outcome != MilestoneOutcome.Rejected), row =>
        {
            Assert.Null(row.ReasonCode);
            Assert.Null(row.RejectionDetails);
        });
    }

    /// <summary>拒絕紀錄會等待採購單的拒絕狀態提交，回滾後不留下拒絕紀錄。</summary>
    [Fact]
    public async Task SkipsRejectionMilestoneWhenBusinessStateRollsBack()
    {
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-108");
        using (var setup = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            (await GetDbContextAsync()).Orders.Add(order);
            await setup.CompleteAsync();
        }

        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            var database = await GetDbContextAsync();
            var persistedOrder = await database.Orders.SingleAsync(item => item.Id == order.Id);
            persistedOrder.MarkRejected();
            await Recorder.RecordRejectionAsync(persistedOrder, MilestoneTestDefinitionProvider.Rejected,
                "POLICY_REJECTED", "來源規則拒絕採購單。");
            await transaction.SaveChangesAsync();

            Assert.NotNull(database.Database.CurrentTransaction);
            Assert.True(await database.Orders.AsNoTracking().AnyAsync(item => item.Id == order.Id && item.IsRejected));
            Assert.Empty(await database.Milestones.AsNoTracking().ToListAsync());
            await transaction.RollbackAsync();
        }

        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        using var lookup = UnitOfWork.Begin(requiresNew: true);
        var restoredOrder = await (await GetDbContextAsync()).Orders.SingleAsync(item => item.Id == order.Id);
        Assert.False(restoredOrder.IsRejected);
        await lookup.CompleteAsync();
    }

    /// <summary>拒絕原因、摘要、HTTP 狀態及可選識別碼的錯誤都由套件記入技術日誌。</summary>
    [Fact]
    public async Task LogsInvalidRejectionParametersWithoutThrowing()
    {
        const string validCode = "POLICY_REJECTED";
        const string validSummary = "來源規則拒絕採購單。";
        var logs = AddRecordingLogs();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-109");

        var invalid = new (string ReasonCode, string Summary, MilestoneRejectionDetails? Details, string Member)[]
        {
            (" ", validSummary, null, "reasonCode"),
            (new string('R', MilestoneConsts.MaxReasonCodeLength + 1), validSummary, null, "reasonCode"),
            (validCode, string.Empty, null, "summary"),
            (validCode, new string('甲', MilestoneConsts.MaxSummaryLength + 1), null, "summary"),
            (validCode, validSummary, new MilestoneRejectionDetails { HttpStatusCode = 99 }, "HttpStatusCode"),
            (validCode, validSummary, new MilestoneRejectionDetails { HttpStatusCode = 600 }, "HttpStatusCode"),
            (validCode, validSummary, new MilestoneRejectionDetails { ResponseId = " " }, "ResponseId"),
            (validCode, validSummary, new MilestoneRejectionDetails
            {
                OperationId = new string('O', MilestoneConsts.MaxRejectionIdentifierLength + 1)
            }, "OperationId"),
            (validCode, validSummary, new MilestoneRejectionDetails
            {
                AttemptId = new string('A', MilestoneConsts.MaxRejectionIdentifierLength + 1)
            }, "AttemptId")
        };

        foreach (var item in invalid)
        {
            await Recorder.RecordRejectionAsync(
                order, MilestoneTestDefinitionProvider.Rejected, item.ReasonCode, item.Summary, item.Details);
            var error = Assert.IsType<AbpValidationException>(logs.Errors.Last());
            Assert.Contains(item.Member, error.ValidationErrors.SelectMany(result => result.MemberNames));
        }

        await Recorder.RecordRejectionAsync(order, "Undeclared", validCode, validSummary);
        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Rejected, outcome: MilestoneOutcome.Rejected);
        Assert.Equal(invalid.Length + 2, logs.Errors.Count);
        Assert.All(logs.Errors.Skip(invalid.Length), error => Assert.IsType<AbpValidationException>(error));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>成功、資訊及拒絕都在業務提交後保存，並使用呼叫當時的租戶。</summary>
    [Fact]
    public async Task PersistsDeferredMilestonesAfterCommitInRecordingTenant()
    {
        var tenantId = Guid.NewGuid();
        var tenant = GetRequiredService<ICurrentTenant>();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-110");
        using var request = new CancellationTokenSource();

        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            var database = await GetDbContextAsync();
            database.Orders.Add(order);
            using (tenant.Change(tenantId))
            {
                await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported,
                    cancellationToken: request.Token);
                await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Retried,
                    outcome: MilestoneOutcome.Information);
                await Recorder.RecordRejectionAsync(order, MilestoneTestDefinitionProvider.Rejected,
                    "POLICY_REJECTED", "來源規則拒絕採購單。");
                await transaction.SaveChangesAsync();
                Assert.Empty(await database.Milestones.ToListAsync());
            }

            request.Cancel();
            await transaction.CompleteAsync();
        }

        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        using (tenant.Change(tenantId))
        {
            var rows = await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number);
            Assert.Equal(
                [MilestoneOutcome.Success, MilestoneOutcome.Information, MilestoneOutcome.Rejected],
                rows.Select(row => row.Outcome).OrderBy(outcome => outcome));
            Assert.All(rows, row => Assert.Equal(tenantId, row.TenantId));
        }
    }

    /// <summary>資料庫拒絕業務提交後的里程碑寫入時，業務資料仍可提交，並產生技術日誌。</summary>
    /// <param name="outcome">各種會延後寫入的結果。</param>
    [Theory]
    [InlineData(MilestoneOutcome.Success)]
    [InlineData(MilestoneOutcome.Information)]
    [InlineData(MilestoneOutcome.Rejected)]
    public async Task KeepsBusinessCommitWhenDeferredMilestoneInsertFails(MilestoneOutcome outcome)
    {
        var logs = AddRecordingLogs();
        await RejectMilestoneInsertsAsync();

        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-111");
        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            (await GetDbContextAsync()).Orders.Add(order);
            if (outcome == MilestoneOutcome.Rejected)
            {
                await Recorder.RecordRejectionAsync(order, MilestoneTestDefinitionProvider.Rejected,
                    "POLICY_REJECTED", "來源規則拒絕採購單。");
            }
            else
            {
                await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported, outcome: outcome);
            }

            Assert.Empty(logs.Errors);
            await transaction.CompleteAsync();
        }

        Assert.IsType<DbUpdateException>(Assert.Single(logs.Errors));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        using var lookup = UnitOfWork.Begin(requiresNew: true);
        Assert.True(await (await GetDbContextAsync()).Orders.AnyAsync(row => row.Id == order.Id));
        await lookup.CompleteAsync();
    }

    /// <summary>業務資料庫寫入無法提交時，業務錯誤照常回給使用端，成功里程碑也隨之取消。</summary>
    [Fact]
    public async Task PreservesBusinessCommitErrorAndSkipsDeferredMilestone()
    {
        var logs = AddRecordingLogs();
        using (var setup = UnitOfWork.Begin(requiresNew: true))
        {
            await (await GetDbContextAsync()).Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER RejectOrder BEFORE INSERT ON TestOrders
                BEGIN SELECT RAISE(ABORT, '測試拒絕新增採購單'); END;
                """);
            await setup.CompleteAsync();
        }

        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-114");
        using (var transaction = UnitOfWork.Begin(requiresNew: true, isTransactional: true))
        {
            (await GetDbContextAsync()).Orders.Add(order);
            await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported);
            await Assert.ThrowsAsync<DbUpdateException>(() => transaction.CompleteAsync());
        }

        Assert.Empty(logs.Errors);
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>取消寫失敗紀錄時，原始業務例外仍由呼叫端決定如何處理。</summary>
    [Fact]
    public async Task PreservesOriginalExceptionWhenFailureRecordingIsCancelled()
    {
        var logs = AddRecordingLogs();
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-112");
        var original = new TimeoutException("廠商逾時。");
        var thrown = await Assert.ThrowsAsync<TimeoutException>(async () =>
        {
            try
            {
                throw original;
            }
            catch (TimeoutException exception)
            {
                await Recorder.RecordFailureAsync(order, MilestoneTestDefinitionProvider.Failed, exception,
                    cancellationToken: new CancellationToken(canceled: true));
                throw;
            }
        });

        Assert.Same(original, thrown);
        Assert.IsAssignableFrom<OperationCanceledException>(Assert.Single(logs.Errors));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>日誌提供者也故障時，記錄驗證錯誤仍不會冒泡至使用端。</summary>
    [Fact]
    public async Task KeepsCallerRunningWhenErrorLoggingAlsoFails()
    {
        var logs = AddRecordingLogs(throwOnError: true);
        var order = new MilestoneTestOrder(Guid.NewGuid(), "PO-113");

        await Recorder.RecordAsync(order, "Undeclared");

        Assert.IsType<AbpValidationException>(Assert.Single(logs.Errors));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>模擬資料庫只拒絕新增里程碑。</summary>
    /// <returns>完成安裝 SQLite 測試觸發器的工作。</returns>
    private async Task RejectMilestoneInsertsAsync()
    {
        using var setup = UnitOfWork.Begin(requiresNew: true);
        await (await GetDbContextAsync()).Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMilestone BEFORE INSERT ON Milestones
            BEGIN SELECT RAISE(ABORT, '測試拒絕寫入'); END;
            """);
        await setup.CompleteAsync();
    }

    /// <summary>將擷取里程碑錯誤的記錄器加入測試宿主。</summary>
    /// <param name="throwOnError">是否模擬寫入技術日誌時故障。</param>
    /// <returns>可用來查閱已收到例外的測試記錄器。</returns>
    private RecordingLogProvider AddRecordingLogs(bool throwOnError = false)
    {
        var provider = new RecordingLogProvider(throwOnError);
        GetRequiredService<ILoggerFactory>().AddProvider(provider);
        return provider;
    }

    /// <summary>在測試中模擬目前已停用的歷史類型及里程碑名稱。</summary>
    /// <param name="order">用於建立歷程的測試採購單。</param>
    /// <param name="entityType">原先保存的實體類型名稱。</param>
    /// <param name="name">原先保存的里程碑名稱。</param>
    /// <returns>完成測試資料準備的工作。</returns>
    private async Task RecordHistoryAsync(MilestoneTestOrder order, string entityType, string name)
    {
        await Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Imported);
        using var setup = UnitOfWork.Begin(requiresNew: true);
        await (await GetDbContextAsync()).Milestones
            .Where(item => item.EntityId == MilestoneEntityId.Format(order))
            .ExecuteUpdateAsync(setter => setter.SetProperty(item => item.EntityType, entityType)
                .SetProperty(item => item.Name, name));
        await setup.CompleteAsync();
    }

    /// <summary>解析目前工作單元內的宿主測試資料內容。</summary>
    /// <returns>目前工作單元內的 DbContext。</returns>
    private Task<MilestonesTestDbContext> GetDbContextAsync()
    {
        return GetRequiredService<IDbContextProvider<MilestonesTestDbContext>>().GetDbContextAsync();
    }

    /// <summary>建立登入身分並指定供 ABP 查閱授權的角色。</summary>
    /// <param name="role">目前登入使用者的角色。</param>
    /// <returns>可交由 ABP 授權處理的登入身分。</returns>
    private static ClaimsPrincipal CreatePrincipal(string role)
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, Guid.NewGuid().ToString("D")),
            new(AbpClaimTypes.UserName, "milestones-test"),
            new(AbpClaimTypes.Role, role)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "MilestonesTest"));
    }

    /// <summary>擷取記錄服務收到的錯誤，可模擬日誌提供者故障。</summary>
    /// <param name="throwOnError">是否在收到錯誤後拋出測試例外。</param>
    private sealed class RecordingLogProvider(bool throwOnError) : ILoggerProvider, ILogger
    {
        /// <summary>取得里程碑記錄服務已送交的技術例外。</summary>
        public List<Exception> Errors { get; } = [];

        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName)
        {
            return categoryName == "MT.Milestones.MilestoneRecorder" ? this : NullLogger.Instance;
        }

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Error;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel) && exception is not null)
            {
                Errors.Add(exception);
                if (throwOnError)
                {
                    throw new InvalidOperationException("測試日誌提供者故障。");
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
