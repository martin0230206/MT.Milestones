using System.Collections.Generic;

namespace MT.Milestones;

/// <summary>提供里程碑定義查詢、列舉及本地化顯示名稱。</summary>
public interface IMilestoneDefinitionManager
{
    /// <summary>確認指定的里程碑名稱是否可用於寫入。</summary>
    /// <param name="entityType">實體類型短名。</param>
    /// <param name="name">要驗證的里程碑名稱。</param>
    /// <returns>已有定義時回傳 <see langword="true"/>。</returns>
    bool IsDefined(string entityType, string name);

    /// <summary>列出已登錄的里程碑名稱。</summary>
    /// <param name="entityType">要列舉名稱的實體類型短名。</param>
    /// <returns>依序數排序的名稱。若群組不存在則回傳空清單。</returns>
    IReadOnlyList<string> GetNames(string entityType);

    /// <summary>取得目前語系的顯示名稱，未定義的歷程仍可讀取原始名稱。</summary>
    /// <param name="entityType">紀錄中原有的實體類型短名。</param>
    /// <param name="name">紀錄中原有的里程碑名稱。</param>
    /// <returns>可取得時回傳本地化名稱，其餘情況回傳已儲存的原始名稱。</returns>
    string GetDisplayName(string entityType, string name);
}
