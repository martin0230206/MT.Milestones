namespace MT.Milestones;

/// <summary>定義里程碑資料及查詢欄位的共同長度限制。</summary>
public static class MilestoneConsts
{
    /// <summary>實體類型短名的最大長度。</summary>
    public const int MaxEntityTypeLength = 128;

    /// <summary>格式化實體識別值的最大長度。</summary>
    public const int MaxEntityIdLength = 64;

    /// <summary>業務單號的最大長度。</summary>
    public const int MaxBusinessKeyLength = 64;

    /// <summary>里程碑名稱的最大長度。</summary>
    public const int MaxNameLength = 64;

    /// <summary>操作者顯示名稱的最大長度。</summary>
    public const int MaxActorLength = 128;

    /// <summary>作業關聯識別碼的最大長度。</summary>
    public const int MaxCorrelationIdLength = 64;

    /// <summary>可顯示摘要的最大長度。</summary>
    public const int MaxSummaryLength = 512;

    /// <summary>拒絕原因代碼的最大長度。</summary>
    public const int MaxReasonCodeLength = 64;

    /// <summary>拒絕明細各個識別碼的最大長度。</summary>
    public const int MaxRejectionIdentifierLength = 128;

    /// <summary>附加資料序列化成 JSON 後可使用的最大 UTF-8 位元組數。</summary>
    public const int MaxDataUtf8Bytes = 4096;
}
