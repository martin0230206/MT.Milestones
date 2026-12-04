namespace MT.Milestones;

/// <summary>定義里程碑模組的資料表與連線名稱。</summary>
public static class MilestonesDbProperties
{
    /// <summary>預設使用的資料庫 schema。</summary>
    public const string DefaultSchema = "Milestones";

    /// <summary>未附加前綴的里程碑資料表名稱。</summary>
    public const string TableName = "Milestones";

    /// <summary>取得或設定宿主建構模型前選定的資料表前綴，預設為空字串。</summary>
    public static string DbTablePrefix { get; set; } = string.Empty;

    /// <summary>取得或設定宿主建構模型前選定的 schema，預設為 <c>Milestones</c>。</summary>
    public static string? DbSchema { get; set; } = DefaultSchema;

    /// <summary>里程碑模組使用的 ABP 連線字串名稱。</summary>
    public const string ConnectionStringName = "Milestones";
}
