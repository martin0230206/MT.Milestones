using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;

namespace MT.Milestones;

/// <summary>供使用端登錄里程碑名稱與顯示用本地化文字。</summary>
public abstract class MilestoneDefinitionProvider : ITransientDependency
{
    /// <summary>填入目前模組需要的實體群組及里程碑定義。</summary>
    /// <param name="context">接收這批里程碑定義的登錄內容。</param>
    public abstract void Define(IMilestoneDefinitionContext context);
}

/// <summary>依實體類型組織里程碑名稱的定義登錄。</summary>
public interface IMilestoneDefinitionContext
{
    /// <summary>建立一個里程碑實體群組。</summary>
    /// <param name="entityType">已登錄或需定義里程碑的實體短名。</param>
    /// <returns>可用來加入里程碑名稱的群組。</returns>
    /// <exception cref="ArgumentException">實體類型短名未填或過長。</exception>
    /// <exception cref="InvalidOperationException">實體類型已有群組。</exception>
    MilestoneDefinitionGroup AddGroup(string entityType);
}

/// <summary>保存某個實體類型可記錄的里程碑名稱。</summary>
public sealed class MilestoneDefinitionGroup
{
    private readonly Dictionary<string, ILocalizableString?> _definitions = new(StringComparer.Ordinal);

    /// <summary>建立一個對應實體短名的群組。</summary>
    /// <param name="entityType">群組使用的實體短名。</param>
    internal MilestoneDefinitionGroup(string entityType)
    {
        EntityType = entityType;
    }

    /// <summary>取得群組對應的實體類型短名。</summary>
    public string EntityType { get; }

    /// <summary>在群組中加入一個可用來寫入的里程碑名稱。</summary>
    /// <param name="name">持久化使用的穩定名稱。</param>
    /// <param name="displayName">選填的本地化顯示文字。</param>
    /// <exception cref="ArgumentException">里程碑名稱未填或過長。</exception>
    /// <exception cref="InvalidOperationException">此群組已有同名定義。</exception>
    public void Add(string name, ILocalizableString? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > MilestoneConsts.MaxNameLength)
        {
            throw new ArgumentException("里程碑名稱未填或超過長度限制。", nameof(name));
        }

        if (!_definitions.TryAdd(name, displayName))
        {
            throw new InvalidOperationException($"實體類型 {EntityType} 已定義里程碑 {name}。");
        }
    }

    /// <summary>取得群組中所有已登錄的名稱。</summary>
    /// <returns>依序數排序的里程碑名稱。</returns>
    internal IReadOnlyList<string> GetNames()
    {
        return _definitions.Keys.Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>嘗試取得指定名稱的顯示文字定義。</summary>
    /// <param name="name">要尋找的里程碑名稱。</param>
    /// <param name="displayName">已登錄的選填顯示文字。</param>
    /// <returns>找到里程碑名稱時回傳 <see langword="true"/>。</returns>
    internal bool TryGetDefinition(string name, out ILocalizableString? displayName)
    {
        return _definitions.TryGetValue(name, out displayName);
    }
}
