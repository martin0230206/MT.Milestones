using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MT.Milestones.Permissions;

namespace MT.Milestones.Web.Pages.Milestones;

/// <summary>
/// 驗證查閱表單，並透過應用服務讀取目前租戶的單據時間軸。
/// </summary>
/// <param name="queryAppService">提供已註冊實體類型及單據時間軸的應用服務。</param>
[Authorize(MilestonesPermissions.View)]
public class IndexModel(IMilestoneQueryAppService queryAppService) : MilestonesPageModel
{
    /// <summary>
    /// 依單號查詢時使用的表單模式值。
    /// </summary>
    public const string ByBusinessKey = "BusinessKey";

    /// <summary>
    /// 依實體識別碼查詢時使用的表單模式值。
    /// </summary>
    public const string ByEntityId = "EntityId";

    /// <summary>
    /// 指出此次請求是否提交了查詢表單。
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public bool Search { get; set; }

    /// <summary>
    /// 要查閱的實體類型。
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? EntityType { get; set; }

    /// <summary>
    /// 查詢表單使用的查詢方式，預設依單號查詢。
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? QueryMode { get; set; } = ByBusinessKey;

    /// <summary>
    /// 完整的單號或實體識別碼，依目前查詢方式解讀。
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? QueryValue { get; set; }

    /// <summary>
    /// 宿主已註冊且可供查閱的實體類型。
    /// </summary>
    public IReadOnlyList<string> EntityTypes { get; private set; } = [];

    /// <summary>
    /// 本次查詢取得的時間軸紀錄。
    /// </summary>
    public IReadOnlyList<MilestoneTimelineItemDto> Timeline { get; private set; } = [];

    /// <summary>
    /// 指出是否已執行查詢，供頁面區分初始狀態、驗證失敗及查無紀錄。
    /// </summary>
    public bool HasSearched { get; private set; }

    /// <summary>
    /// 載入查詢選項，並在收到有效的表單條件時讀取目前租戶的單據時間軸。
    /// </summary>
    /// <param name="cancellationToken">隨目前 HTTP 請求取消的權杖。</param>
    /// <returns>代表選項或時間軸載入作業的工作。</returns>
    /// <exception cref="OperationCanceledException">載入選項或查詢作業收到取消訊號。</exception>
    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        EntityTypes = await queryAppService.GetEntityTypesAsync(cancellationToken);
        if (!Search)
        {
            return;
        }

        var entityType = EntityType ?? string.Empty;
        var value = QueryValue ?? string.Empty;
        var queryByBusinessKey = QueryMode == ByBusinessKey;
        var maxQueryLength = queryByBusinessKey ? MilestoneConsts.MaxBusinessKeyLength : MilestoneConsts.MaxEntityIdLength;

        if (!EntityTypes.Contains(entityType, StringComparer.Ordinal))
        {
            ModelState.AddModelError(nameof(EntityType), L["MilestonesPage:InvalidEntityType"]);
        }

        if (QueryMode is not (ByBusinessKey or ByEntityId))
        {
            ModelState.AddModelError(nameof(QueryMode), L["MilestonesPage:InvalidQueryMode"]);
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            ModelState.AddModelError(nameof(QueryValue), L["MilestonesPage:RequiredQueryValue"]);
        }
        else if (value.Length > maxQueryLength)
        {
            ModelState.AddModelError(nameof(QueryValue), L["MilestonesPage:QueryValueTooLong", maxQueryLength]);
        }

        if (!ModelState.IsValid)
        {
            return;
        }

        Timeline = await queryAppService.GetTimelineAsync(
            new MilestoneTimelineInput
            {
                EntityType = entityType,
                Value = value,
                UseBusinessKey = queryByBusinessKey
            },
            cancellationToken);
        HasSearched = true;
    }
}
