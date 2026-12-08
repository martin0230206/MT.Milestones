using Volo.Abp.Reflection;

namespace MT.Milestones.Permissions;

/// <summary>定義 ABP 權限管理使用的里程碑權限名稱。</summary>
public class MilestonesPermissions
{
    /// <summary>業務里程碑的權限群組名稱。</summary>
    public const string GroupName = "Milestones";

    /// <summary>允許查閱目前租戶里程碑的權限。</summary>
    public const string View = GroupName + ".View";

    /// <summary>定義排程執行功能的獨立權限。</summary>
    public static class JobRuns
    {
        /// <summary>允許查閱目前租戶的排程執行清單及明細。</summary>
        public const string View = GroupName + ".JobRuns.View";
    }

    /// <summary>取得里程碑層級的權限常數清單。</summary>
    /// <returns>已宣告的權限及其群組識別值。</returns>
    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(MilestonesPermissions));
    }
}
