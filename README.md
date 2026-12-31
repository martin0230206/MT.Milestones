# MT.Milestones

`MT.Milestones` 記錄業務事件與排程執行進度。ABP 後台可依單號或實體 ID 查看單據歷程，也可依排程名稱查看歷次執行。

## 版本相容性

此相容版以 **.NET 9／ABP Framework 9.2.4** 為目標，可導入採用此版本組合的既有 ABP 主機。使用原始碼建置 `MT.Milestones.slnx` 時，使用 .NET 9.0.200 以上的 .NET 9 SDK。

`.NET 10／ABP 10.7` 的套件與原始碼可在 Git 的 `feature/milestone-rejection` 分支查閱。Microsoft 已於 2026 年 11 月 10 日結束 .NET 9 支援。 [Microsoft .NET 支援生命週期](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)

## 從 GitHub Packages 安裝

### 使用端需要安裝哪些套件

使用 EF Core 記錄業務事件或排程進度時，**直接安裝前兩個套件**。需要在同站 MVC／Razor Pages 後台查閱單據歷程與排程執行紀錄時，**再安裝後兩個套件，共四個**。

| 使用端專案 | 直接安裝的 NuGet 套件 | 用途 |
| --- | --- | --- |
| `YourProject.Domain` | `MT.Milestones.Domain` | 登錄事件、注入 `IMilestoneRecorder` 記錄里程碑 |
| `YourProject.EntityFrameworkCore` | `MT.Milestones.EntityFrameworkCore` | 設定資料表與儲存服務 |
| `YourProject.Application` | `MT.Milestones.Application` | 提供後台查詢服務及權限檢查 |
| `YourProject.Web` | `MT.Milestones.Web` | 加入後台選單、查詢頁面與明細 |

NuGet 會自動帶入 `MT.Milestones.Domain.Shared`，接入後台時也會帶入 `MT.Milestones.Application.Contracts`。這兩個相依套件無須另外安裝。

### 設定套件來源與安裝

在使用端的 NuGet 套件來源加入 `https://nuget.pkg.github.com/OWNER/index.json`，將 `OWNER` 換成此儲存庫所屬的 GitHub 帳號或組織，並保留 nuget.org 以還原 ABP 等相依套件。

本機使用具有套件讀取權限的 GitHub 帳號及具備 `read:packages` 的傳統個人存取權杖（PAT classic）登入。請勿將權杖提交至 Git。其他儲存庫的 GitHub Actions 可在取得套件讀取授權後，使用具備 `packages: read` 的 `GITHUB_TOKEN`。詳見 [GitHub 的 NuGet 驗證與安裝說明](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry)。

以下以 `v1.2.3-preview.1` 為例。請從使用端方案根目錄執行，將專案路徑換成實際位置，所有套件使用相同的已發布版號，去掉 Git 標籤開頭的 `v`。

```shell
# 記錄與儲存
dotnet add src/YourProject.Domain package MT.Milestones.Domain --version 1.2.3-preview.1
dotnet add src/YourProject.EntityFrameworkCore package MT.Milestones.EntityFrameworkCore --version 1.2.3-preview.1

# 需要同站後台時再執行
dotnet add src/YourProject.Application package MT.Milestones.Application --version 1.2.3-preview.1
dotnet add src/YourProject.Web package MT.Milestones.Web --version 1.2.3-preview.1
```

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

在使用端的應用層模組加入 `[DependsOn(typeof(MilestonesApplicationModule))]`，在同站 MVC／Razor Pages 主機模組加入 `[DependsOn(typeof(MilestonesWebModule))]`，並確認主機已載入使用端的應用層模組。若查詢服務與頁面都安裝在同一個主機專案，可直接在主機模組加入 `[DependsOn(typeof(MilestonesWebModule), typeof(MilestonesApplicationModule))]`。主機沿用現有的 ABP 主題與角色權限管理。

在角色權限中授予「業務里程碑」群組下的「查閱里程碑」(`Milestones.View`)。有權限的使用者可從「管理 → 業務里程碑」查閱目前租戶的所有單據歷程。實體類型搭配完整單號或實體 ID 查詢，結果依發生時間由早到晚排列。

## 排程執行紀錄

同站 MVC／Razor Pages 主機依上節接入模組後，可在「業務里程碑」群組授予獨立的查閱權限 `Milestones.JobRuns.View`。使用者從「管理 → 排程執行紀錄」選擇排程，查看目前租戶的歷次執行。清單依開始時間由新到舊分頁，可依狀態篩選並點開單次時間軸。頁面使用同站的 `IMilestoneJobRunQueryAppService`。

在宿主模組的 `ConfigureServices` 登錄排程用的實體、事件和對應的排程。每支排程使用固定的代碼作為 `BusinessKey`，每次執行使用新的 ID 作為 `EntityId`。排程的 `EntityType` 使用套件保留的 `JobRun.` 前綴。即使之後移除排程登錄，該類型的歷史仍受排程查閱權限保護。可在同一類型用不同代碼登錄多支排程，代碼須穩定且在宿主資料庫的定序規則下唯一。

```csharp
Configure<MilestoneOptions>(options =>
{
    options.Entities.Add<ErpImportRun>("JobRun.ErpImport", run => run.JobKey);
    options.DefinitionProviders.Add<ErpImportMilestones>();
    options.JobRuns.Add(
        entityType: "JobRun.ErpImport",
        jobKey: "ERP-IMPORT",
        startedEventName: "Started",
        completedEventName: "Completed",
        failedEventName: "Failed",
        displayName: new FixedLocalizableString("ERP 採購單匯入"));
});
```

```csharp
/// <summary>代表一次 ERP 匯入執行，提供各里程碑共用的主鍵。</summary>
/// <param name="id">每次執行產生的新主鍵。</param>
public sealed class ErpImportRun(Guid id) : Volo.Abp.Domain.Entities.Entity<Guid>(id)
{
    /// <summary>取得 ERP 匯入排程的固定代碼。</summary>
    public string JobKey => "ERP-IMPORT";
}

/// <summary>宣告 ERP 匯入可記錄的事件。</summary>
public sealed class ErpImportMilestones : MilestoneDefinitionProvider
{
    /// <summary>在排程的事件群組加入開始、進度、完成和失敗。</summary>
    /// <param name="context">接收事件定義的上下文。</param>
    public override void Define(IMilestoneDefinitionContext context)
    {
        var events = context.AddGroup("JobRun.ErpImport");
        events.Add("Started", new FixedLocalizableString("開始匯入"));
        events.Add("Progressed", new FixedLocalizableString("匯入進度"));
        events.Add("Completed", new FixedLocalizableString("匯入完成"));
        events.Add("Failed", new FixedLocalizableString("匯入失敗"));
    }
}
```

在背景工作中注入現有的 `IMilestoneRecorder`，以同一個執行實體寫入開始、進度和結果。以下的匯入方法由宿主提供。

```csharp
var run = new ErpImportRun(Guid.NewGuid());
await recorder.RecordAsync(run, "Started", outcome: MilestoneOutcome.Information);

try
{
    var imported = await ImportFirstBatchAsync();
    await recorder.RecordAsync(run, "Progressed",
        summary: $"已匯入 {imported} 筆。", outcome: MilestoneOutcome.Information);

    imported += await ImportRemainingBatchesAsync();
    await recorder.RecordAsync(run, "Completed", summary: $"已匯入 {imported} 筆。");
}
catch (Exception exception)
{
    await recorder.RecordFailureAsync(run, "Failed", exception,
        summary: exception is TimeoutException ? "ERP 連線逾時。" : null);
    throw;
}
```

清單會列出已寫入開始事件的執行。完成和失敗各依登錄的事件名稱及其對應結果判斷。若已開始但尚未保存終態，畫面會顯示沒有結束紀錄，像是程序已停止、寫入未成功或排程仍在執行，都可能出現這個狀態。若希望在排程尚未結束時就看到進度，請讓各進度點的業務工作單元及時提交，或在沒有業務工作單元的範圍記錄。

排程事件沿用既有里程碑表。原本已完成里程碑資料庫移轉的宿主可以直接使用既有 schema。新版排程清單依登錄後的 `JobRun.` 類型讀取紀錄，採用其他類型寫入的舊紀錄沿用原查閱方式。

## GitHub Actions 建置與發布

工作流程建置完整方案，只發布[安裝說明](#使用端需要安裝哪些套件)中的四個直接安裝套件與兩個相依套件。`MT.Milestones.HttpApi`、`MT.Milestones.HttpApi.Client` 和 `MT.Milestones.Installer` 保留原始碼並參與建置，不打包或發布。

**Git 標籤是所有分層套件唯一的版本來源。** 使用小寫 `v` 加三段版號，可附預發行識別碼。例如 `v1.2.3` 會產生 `1.2.3`，`v1.2.3-rc.1` 會產生 `1.2.3-rc.1`。不接受省略版本段、數字前置零或 `+build` 中繼資料。發布時無須修改 `common.props` 或各專案檔。

| [工作流程](.github/workflows/ci-cd.yml) 的觸發方式 | 執行內容 |
| --- | --- |
| PR、推送至 `main`、手動選擇分支 | 以 Release 組態還原、建置及測試，提供 `test-results` 報告 |
| 手動選擇版本標籤 | 另依標籤打包、核對套件清單與版號，提供 `nuget-packages` 下載 |
| 推送 `v*` 標籤 | 驗證標籤並完成上述步驟後，發布至 GitHub Packages |

整合測試使用記憶體 SQLite，無須設定外部資料庫。建議在 GitHub 設定 `v*` 標籤規則，限制可建立或變更發行標籤的人員。

1. 確認 GitHub 儲存庫已啟用 Actions，且組織允許建立套件。發布工作使用內建的 `GITHUB_TOKEN` 與 `packages: write`，無須建立發布用 PAT。若套件已存在，請確認該儲存庫有寫入權限。
2. 將工作流程與要發布的程式碼提交並推送至 GitHub。每次變更套件內容都應使用新標籤。
3. 在要發布的提交上建立並推送標籤。以下以遠端名稱 `origin` 及預覽版 `v1.2.3-preview.1` 為例。

```shell
git tag -a v1.2.3-preview.1 -m "發布 1.2.3-preview.1"
git push origin v1.2.3-preview.1
```

驗證通過後，發布工作直接使用該次建置的套件。若部分套件已上傳，可重新執行失敗的發布工作，略過已存在的版本。首次發布後，請在 GitHub Packages 確認套件可見性及使用端的讀取權限。

### 本機打包

未加標籤時仍可執行 `dotnet build` 與 `dotnet test`。要在本機試打包，請在乾淨的工作目錄切換至有且只有一個 `v*` 版本標籤的提交，並於專案根目錄使用 PowerShell 7 執行下列命令。腳本只讀取目前提交的標籤，不會建立標籤或發布套件。

```powershell
dotnet pack MT.Milestones.slnx -c Release -o artifacts/packages "-p:MilestonesGitTag=$(./eng/Get-PackageTag.ps1)"
```
