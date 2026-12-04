namespace MT.Milestones;

/// <summary>表示業務里程碑的結果。</summary>
public enum MilestoneOutcome : byte
{
    /// <summary>業務操作已成功。</summary>
    Success = 1,

    /// <summary>業務操作已失敗。</summary>
    Failure = 2,

    /// <summary>記錄業務資訊。</summary>
    Information = 3,

    /// <summary>來源已明確拒絕這次業務操作。</summary>
    Rejected = 4
}
