using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Localization;

namespace MT.Milestones;

/// <summary>管理可查閱的排程及其開始與結束事件定義，供宿主啟動時登錄。</summary>
public sealed class MilestoneJobRunRegistry
{
    /// <summary>為排程查閱永久保留的實體類型前綴。</summary>
    public const string EntityTypePrefix = "JobRun.";

    /// <summary>依實體類型與排程代碼索引已登錄的排程。</summary>
    private readonly Dictionary<string, Dictionary<string, MilestoneJobRunDefinition>> _jobs =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>登錄固定排程及進入、離開執行的三種明確事件。</summary>
    /// <param name="entityType">由實體登錄規則寫入里程碑的短名，須使用保留前綴及非空白後綴。</param>
    /// <param name="jobKey">固定排程代碼，須由實體登錄規則寫入業務單號。</param>
    /// <param name="startedEventName">代表開始執行的里程碑名稱。</param>
    /// <param name="completedEventName">搭配成功結果代表執行正常結束的里程碑名稱。</param>
    /// <param name="failedEventName">搭配失敗結果代表執行失敗結束的里程碑名稱。</param>
    /// <param name="displayName">排程的選填本地化名稱，未指定時顯示排程代碼。</param>
    /// <exception cref="ArgumentException">識別值格式無效、實體短名缺少保留前綴，或三種事件名稱重複。</exception>
    /// <exception cref="InvalidOperationException">排程已登錄，或同一實體短名使用不同大小寫登錄。</exception>
    public void Add(
        string entityType,
        string jobKey,
        string startedEventName,
        string completedEventName,
        string failedEventName,
        ILocalizableString? displayName = null)
    {
        ValidateName(entityType, MilestoneConsts.MaxEntityTypeLength, nameof(entityType));
        ValidateName(jobKey, MilestoneConsts.MaxBusinessKeyLength, nameof(jobKey));
        ValidateName(startedEventName, MilestoneConsts.MaxNameLength, nameof(startedEventName));
        ValidateName(completedEventName, MilestoneConsts.MaxNameLength, nameof(completedEventName));
        ValidateName(failedEventName, MilestoneConsts.MaxNameLength, nameof(failedEventName));
        if (!IsReservedEntityType(entityType) || entityType.Length == EntityTypePrefix.Length)
        {
            throw new ArgumentException($"排程實體短名須使用 {EntityTypePrefix} 作為前綴並加上名稱。", nameof(entityType));
        }

        var eventNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            startedEventName, completedEventName, failedEventName
        };
        if (eventNames.Count != 3)
        {
            throw new ArgumentException("開始、完成與失敗事件須使用不同的里程碑名稱。");
        }

        if (!_jobs.TryGetValue(entityType, out var definitions))
        {
            definitions = new Dictionary<string, MilestoneJobRunDefinition>(StringComparer.OrdinalIgnoreCase);
            _jobs.Add(entityType, definitions);
        }
        else if (definitions.Values.First().EntityType != entityType)
        {
            throw new InvalidOperationException("同一實體類型的排程須使用一致的短名大小寫。");
        }

        var definition = new MilestoneJobRunDefinition(
            entityType, jobKey, startedEventName, completedEventName, failedEventName, displayName);
        if (!definitions.TryAdd(jobKey, definition))
        {
            throw new InvalidOperationException($"實體類型 {entityType} 的排程 {jobKey} 已登錄。");
        }
    }

    /// <summary>依實體短名與固定排程代碼取得登錄內容。</summary>
    /// <param name="entityType">里程碑的實體類型短名。</param>
    /// <param name="jobKey">里程碑業務單號使用的排程代碼。</param>
    /// <returns>登錄的排程，找不到時為空。</returns>
    public MilestoneJobRunDefinition? Find(string entityType, string jobKey)
    {
        return _jobs.TryGetValue(entityType, out var definitions) ? definitions.GetValueOrDefault(jobKey) : null;
    }

    /// <summary>取得宿主已登錄的所有排程。</summary>
    /// <returns>已登錄的排程快照。</returns>
    public IReadOnlyList<MilestoneJobRunDefinition> GetAll()
    {
        return _jobs.Values.SelectMany(definitions => definitions.Values).ToArray();
    }

    /// <summary>辨識通用業務查閱介面須保留給排程專用權限的實體短名。</summary>
    /// <param name="entityType">里程碑的實體類型短名。</param>
    /// <returns>該短名使用保留前綴時為真，即使相應的排程已移除登錄。</returns>
    public static bool IsReservedEntityType(string? entityType)
    {
        return entityType?.StartsWith(EntityTypePrefix, StringComparison.OrdinalIgnoreCase) == true;
    }

    /// <summary>檢查排程設定值可直接與持久化的欄位比對。</summary>
    /// <param name="value">要保存或辨識的設定值。</param>
    /// <param name="maxLength">對應欄位的最大長度。</param>
    /// <param name="parameterName">設定值所在的參數名稱。</param>
    /// <exception cref="ArgumentException">值為空白、包含頭尾空白或長度超過限制。</exception>
    private static void ValidateName(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        if (value.Length > maxLength || value.Trim().Length != value.Length)
        {
            throw new ArgumentException("排程識別值不得超過欄位長度或包含頭尾空白。", parameterName);
        }
    }
}

/// <summary>指定如何將同一支排程的里程碑解讀為執行結果。</summary>
/// <param name="EntityType">里程碑的實體短名。</param>
/// <param name="JobKey">對應業務單號的固定排程代碼。</param>
/// <param name="StartedEventName">明確開始事件的里程碑名稱。</param>
/// <param name="CompletedEventName">明確成功結束事件的里程碑名稱。</param>
/// <param name="FailedEventName">明確失敗結束事件的里程碑名稱。</param>
/// <param name="DisplayName">本地化的選填排程名稱。</param>
public sealed record MilestoneJobRunDefinition(
    string EntityType,
    string JobKey,
    string StartedEventName,
    string CompletedEventName,
    string FailedEventName,
    ILocalizableString? DisplayName);
