using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using MT.Milestones.Permissions;
using Volo.Abp;

namespace MT.Milestones;

/// <summary>在應用層檢查查閱權限，將目前租戶的里程碑映射為唯讀資料。</summary>
/// <param name="reader">查詢目前租戶里程碑的領域服務。</param>
/// <param name="definitions">讀取里程碑顯示名稱的服務。</param>
/// <param name="options">已登錄的實體類型及定義提供者。</param>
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
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <inheritdoc />
    public virtual async Task<List<MilestoneTimelineItemDto>> GetTimelineAsync(
        MilestoneTimelineInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var milestones = input.UseBusinessKey
            ? await reader.GetTimelineByBusinessKeyAsync(input.EntityType, input.Value, cancellationToken)
            : await reader.GetTimelineAsync(input.EntityType, input.Value, cancellationToken);

        return milestones.Select(item =>
        {
            var (reasonCode, rejectionDetails) = item.GetRejection();
            return new MilestoneTimelineItemDto
            {
                Id = item.Id,
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                BusinessKey = item.BusinessKey,
                Name = item.Name,
                DisplayName = definitions.GetDisplayName(item.EntityType, item.Name),
                Outcome = item.Outcome,
                OccurredAt = item.OccurredAt,
                Summary = item.Summary,
                ReasonCode = reasonCode,
                RejectionDetails = rejectionDetails,
                Actor = item.Actor,
                CorrelationId = item.CorrelationId
            };
        }).ToList();
    }
}
