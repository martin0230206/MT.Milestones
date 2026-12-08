namespace MT.Milestones;

/// <summary>由業務與排程查閱介面共用的唯讀里程碑映射。</summary>
internal static class MilestoneTimelineMapping
{
    /// <summary>將一筆里程碑轉為時間軸顯示資料，並解析目前語系的事件名稱。</summary>
    /// <param name="item">要顯示的持久化紀錄。</param>
    /// <param name="definitions">提供里程碑顯示名稱的定義服務。</param>
    /// <returns>與資料庫實體分離的顯示資料。</returns>
    internal static MilestoneTimelineItemDto Map(Milestone item, IMilestoneDefinitionManager definitions)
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
    }
}
