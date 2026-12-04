using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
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

    /// <summary>成功紀錄與業務資料都已寫入目前交易，回滾後兩者一併消失。</summary>
    [Fact]
    public async Task RollsBackSuccessfulMilestoneWithBusinessOrder()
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
            Assert.Equal(1, await database.Milestones.CountAsync());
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
        using (var setup = UnitOfWork.Begin(requiresNew: true))
        {
            await (await GetDbContextAsync()).Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER RejectMilestone BEFORE INSERT ON Milestones
                BEGIN SELECT RAISE(ABORT, '測試拒絕寫入'); END;
                """);
            await setup.CompleteAsync();
        }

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
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
    }

    /// <summary>定義名稱與資料大小都在開始儲存前驗證，失敗紀錄也會傳遞驗證錯誤。</summary>
    [Fact]
    public async Task RejectsUndefinedNamesAndOversizeDataBeforePersistence()
    {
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

        await Assert.ThrowsAsync<AbpValidationException>(() => Recorder.RecordAsync(order, "Undeclared"));
        await Assert.ThrowsAsync<AbpValidationException>(() =>
            Recorder.RecordFailureAsync(order, "Undeclared", new TimeoutException()));
        await Assert.ThrowsAsync<AbpValidationException>(() =>
            Recorder.RecordFailureAsync(order, MilestoneTestDefinitionProvider.Failed,
                new TimeoutException(), data: new string('甲', MilestoneConsts.MaxDataUtf8Bytes)));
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

    /// <summary>拒絕紀錄與採購單的拒絕狀態更新在同一筆交易中寫入及回滾。</summary>
    [Fact]
    public async Task RollsBackRejectionTogetherWithChangedBusinessState()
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
            Assert.Equal(MilestoneOutcome.Rejected, (await database.Milestones.AsNoTracking().SingleAsync()).Outcome);
            await transaction.RollbackAsync();
        }

        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
        using var lookup = UnitOfWork.Begin(requiresNew: true);
        var restoredOrder = await (await GetDbContextAsync()).Orders.SingleAsync(item => item.Id == order.Id);
        Assert.False(restoredOrder.IsRejected);
        await lookup.CompleteAsync();
    }

    /// <summary>拒絕原因、摘要、HTTP 狀態及可選識別碼都須在儲存前通過驗證。</summary>
    [Fact]
    public async Task RejectsInvalidRejectionParametersBeforeWriting()
    {
        const string validCode = "POLICY_REJECTED";
        const string validSummary = "來源規則拒絕採購單。";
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
            var error = await Assert.ThrowsAsync<AbpValidationException>(() =>
                Recorder.RecordRejectionAsync(
                    order, MilestoneTestDefinitionProvider.Rejected, item.ReasonCode, item.Summary, item.Details));
            Assert.Contains(item.Member, error.ValidationErrors.SelectMany(result => result.MemberNames));
        }

        await Assert.ThrowsAsync<AbpValidationException>(() =>
            Recorder.RecordRejectionAsync(order, "Undeclared", validCode, validSummary));
        await Assert.ThrowsAsync<AbpValidationException>(() =>
            Recorder.RecordAsync(order, MilestoneTestDefinitionProvider.Rejected, outcome: MilestoneOutcome.Rejected));
        Assert.Empty(await Reader.GetTimelineByBusinessKeyAsync(MilestoneTestDefinitionProvider.EntityType, order.Number));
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
}
