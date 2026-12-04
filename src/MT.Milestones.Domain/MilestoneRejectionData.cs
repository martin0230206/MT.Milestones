namespace MT.Milestones;

/// <summary>表示拒絕紀錄在既有附加資料欄位使用的版本化格式。</summary>
/// <param name="Version">拒絕附加資料的格式版本。</param>
/// <param name="ReasonCode">業務來源提供的拒絕原因代碼。</param>
/// <param name="Details">選填的結構化拒絕明細。</param>
internal sealed record MilestoneRejectionData(int Version, string ReasonCode, MilestoneRejectionDetails? Details)
{
    /// <summary>目前可讀寫的拒絕附加資料格式版本。</summary>
    public const int CurrentVersion = 1;
}
