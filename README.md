# MT.Milestones

`MT.Milestones` 是業務里程碑模組。使用端可記下單據的處理時間、結果和摘要，再由 ABP 後台依單號或實體 ID 查閱歷程。

## 版本相容性

此相容版以 **.NET 9／ABP Framework 9.2.4** 為目標，可導入採用此版本組合的既有 ABP 主機。使用原始碼建置 `MT.Milestones.slnx` 時，使用 .NET 9.0.200 以上的 .NET 9 SDK。

`.NET 10／ABP 10.7` 的套件與原始碼可在 Git 的 `feature/milestone-rejection` 分支查閱。Microsoft 已於 2026 年 11 月 10 日結束 .NET 9 支援。 [Microsoft .NET 支援生命週期](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)

## 接入記錄與儲存

1. 在使用端的領域層參考 `MT.Milestones.Domain`，並在 ABP 模組加入 `[DependsOn(typeof(MilestonesDomainModule))]`。
2. 在資料存取層參考 `MT.Milestones.EntityFrameworkCore`，並在 ABP 模組加入 `[DependsOn(typeof(MilestonesEntityFrameworkCoreModule))]`。
3. 在存放業務表的 `DbContext` 實作 `IMilestonesDbContext`、宣告 `DbSet<Milestone> Milestones`，並加上 `[ReplaceDbContext(typeof(IMilestonesDbContext))]`。在其 `OnModelCreating` 呼叫 `builder.ConfigureMilestones()`。里程碑與業務表可放在同一個資料庫，記錄時各用自己的工作單元。
4. 從使用端的 EF Core 專案產生並套用資料庫移轉。

資料庫內容介面和模型擴充在 `MT.Milestones.EntityFrameworkCore` 命名空間，實體在 `MT.Milestones`，而 `ReplaceDbContextAttribute` 在 `Volo.Abp.DependencyInjection`。

預設資料表為 `Milestones.Milestones`。在使用端 ABP 模組的 `PreConfigureServices` 設定 `MilestonesDbProperties.DbTablePrefix` 與 `MilestonesDbProperties.DbSchema`，即可設定表名前綴和覆蓋 schema。變更前綴或 schema 後，以使用端的移轉更新實際資料庫。

使用 SQLite 等沒有 schema 的資料庫時，可在宿主模型呼叫 `builder.ConfigureMilestones(tablePrefix: "", schema: null)`。

## 登錄並記錄里程碑

在使用端 ABP 模組的 `ConfigureServices` 登錄實體的穩定短名、單號規則和定義提供者。

```csharp
Configure<MilestoneOptions>(options =>
{
    options.Entities.Add<PurchaseOrder>("PurchaseOrder", order => order.Number);
    options.DefinitionProviders.Add<PurchaseOrderMilestones>();
});
```

```csharp
/// <summary>宣告採購單可記錄的里程碑。</summary>
public sealed class PurchaseOrderMilestones : MilestoneDefinitionProvider
{
    /// <summary>在採購單的里程碑群組加入匯入事件。</summary>
    /// <param name="context">接收里程碑定義的上下文。</param>
    public override void Define(IMilestoneDefinitionContext context)
    {
        context.AddGroup("PurchaseOrder").Add("Imported", new FixedLocalizableString("匯入完成"));
    }
}
```

使用端可把 `FixedLocalizableString` 換成自己的 ABP 在地化資源。記錄時注入 `IMilestoneRecorder`，從業務交易中呼叫 `await recorder.RecordAsync(order, "Imported", summary: "已匯入採購單");`。可用 `MilestoneEntityId.Format(entity)` 取得與查詢相同的實體識別值。儲存時會帶入目前租戶、操作人及關聯識別碼，發生時間採用宿主的 `IClock`。

`RecordAsync` 與 `RecordRejectionAsync` 有目前的 ABP 工作單元時，會先擷取要記錄的資料，等業務工作單元成功提交後，再用獨立交易嘗試寫入。業務回滾時，延後的紀錄會一併取消。沒有目前工作單元時，套件會立即用獨立交易嘗試寫入。

在業務例外的 `catch` 呼叫 `RecordFailureAsync`，然後使用 `throw;` 保留原例外。失敗里程碑會立即用獨立交易嘗試寫入，預設以例外類型作為摘要，也能傳入可呈現給使用者的摘要。若外層交易的鎖會阻擋寫入，可等外層回滾後再記錄。

名稱未定義、無效輸入、序列化失敗、記錄取消或寫入失敗時，套件會嘗試寫入技術日誌，呼叫端可繼續執行。傳入的取消權杖用於準備與立即寫入。業務成功提交後，套件會獨立嘗試延後的寫入。呼叫完成表示已嘗試寫入或已安排提交後寫入，業務成功時仍可能因資料庫故障而缺少里程碑。選填的附加資料保存為 JSON，每筆上限為 4,096 個 UTF-8 位元組。

### 記錄廠商回覆的業務拒絕

收到可判定為拒絕的回覆時，可直接傳入已定義的里程碑名稱、穩定原因碼和可顯示的摘要。

```csharp
await recorder.RecordRejectionAsync(
    order,
    "VendorRejected",
    reasonCode: response.ErrorCode,
    summary: response.DisplayMessage);
```

需要保留 HTTP 狀態或回應識別碼時，再傳入選填的 `MilestoneRejectionDetails`。

```csharp
await recorder.RecordRejectionAsync(
    order,
    "VendorRejected",
    reasonCode: response.ErrorCode,
    summary: response.DisplayMessage,
    details: new MilestoneRejectionDetails
    {
        HttpStatusCode = 200,
        ResponseId = response.Id,
        AttemptId = sendAttemptId
    });
```

選填欄位另支援 `OperationId` 與含時區偏移的 `SourceOccurredAt`。後台會先顯示「業務拒絕」、摘要與原因碼，有提供技術欄位時可另行展開。若廠商以 HTTP 200 回覆業務拒絕，里程碑仍會顯示「業務拒絕」。

業務拒絕沿用上述提交後寫入的規則。原因碼及技術資訊保存於既有 JSON 欄位，可使用現有資料表。使用端若有自己的 `IMilestoneRecorder` 實作，可依上述規則處理記錄和錯誤日誌。

## ABP 後台

在同站 MVC／Razor Pages 主機參考 `MT.Milestones.Web` 與 `MT.Milestones.Application`，並在主機模組加入 `[DependsOn(typeof(MilestonesWebModule), typeof(MilestonesApplicationModule))]`。主機沿用現有的 ABP 主題與角色權限管理。

在角色權限中授予「業務里程碑」群組下的「查閱里程碑」(`Milestones.View`)。有權限的使用者可從「管理 → 業務里程碑」查閱目前租戶的所有單據歷程。實體類型搭配完整單號或實體 ID 查詢，結果依發生時間由早到晚排列。

開發期間可透過專案參考接入模組，也可以將 `src` 下的分層專案打包成 NuGet 套件。此相容版為 `0.1.0-preview.5`。
