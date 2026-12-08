namespace MT.Milestones.Web.Menus;

/// <summary>
/// 定義業務里程碑模組的後台選單識別。
/// </summary>
public class MilestonesMenus
{
    /// <summary>
    /// 業務里程碑選單的命名空間前綴。
    /// </summary>
    public const string Prefix = "Milestones";

    /// <summary>
    /// 查閱頁面用於標示目前所在選單的識別名稱。
    /// </summary>
    public const string Timeline = Prefix + ".Timeline";

    /// <summary>
    /// 排程執行清單和明細使用的選單識別名稱。
    /// </summary>
    public const string JobRuns = Prefix + ".JobRuns";
}
