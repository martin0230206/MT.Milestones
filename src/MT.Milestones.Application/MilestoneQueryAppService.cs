using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using MT.Milestones.Permissions;
using Volo.Abp;
using Volo.Abp.Authorization;

namespace MT.Milestones;

/// <summary>在應用層檢查查閱權限，將目前租戶的業務里程碑映射為唯讀資料。</summary>
/// <param name="reader">查詢目前租戶紀錄的領域服務。</param>
/// <param name="definitions">讀取里程碑顯示名稱的服務。</param>
/// <param name="options">提供已登錄實體類型與排程保留範圍的選項。</param>
[Authorize(MilestonesPermissions.View)]
[RemoteService(false)]
public class MilestoneQueryAppService(
    IMilestoneReader reader,
    IMilestoneDefinitionManager definitions,
    IOptions<MilestoneOptions> options) : MilestonesAppService, IMilestoneQueryAppService
{
    /// <inheritdoc />
    public virtual async Task<List<string>> GetEntityTypesAsync(CancellationToken cancellationToken = default)
    {
        var recorded = await reader.GetRecordedEntityTypesAsync(cancellationToken);
        return options.Value.Entities.GetEntityTypes()
            .Union(recorded, StringComparer.Ordinal)
            .Where(entityType => !MilestoneJobRunRegistry.IsReservedEntityType(entityType))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <inheritdoc />
    public virtual async Task<List<MilestoneTimelineItemDto>> GetTimelineAsync(
        MilestoneTimelineInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (MilestoneJobRunRegistry.IsReservedEntityType(input.EntityType))
        {
            throw new AbpAuthorizationException();
        }

        var milestones = input.UseBusinessKey
            ? await reader.GetTimelineByBusinessKeyAsync(input.EntityType, input.Value, cancellationToken)
            : await reader.GetTimelineAsync(input.EntityType, input.Value, cancellationToken);

        // 依持久化的實體短名再檢查一次，以涵蓋資料庫定序的等價輸入。
        return milestones.Where(row => !MilestoneJobRunRegistry.IsReservedEntityType(row.EntityType))
            .Select(row => MilestoneTimelineMapping.Map(row, definitions))
            .ToList();
    }
}
