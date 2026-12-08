using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Collections;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>設定可記錄的實體類型與里程碑定義提供者。</summary>
public sealed class MilestoneOptions
{
    /// <summary>取得實體類型及業務單號規則的登錄集合。</summary>
    public MilestoneEntityRegistry Entities { get; } = new();

    /// <summary>取得供排程查閱使用的定義登錄集合。</summary>
    public MilestoneJobRunRegistry JobRuns { get; } = new();

    /// <summary>取得使用端載入的定義提供者類型清單。</summary>
    public ITypeList<MilestoneDefinitionProvider> DefinitionProviders { get; } = new TypeList<MilestoneDefinitionProvider>();
}

/// <summary>關聯業務實體 CLR 型別、穩定短名及選用單號。</summary>
public sealed class MilestoneEntityRegistry
{
    private readonly Dictionary<Type, MilestoneEntityRegistration> _registrations = new();
    private readonly HashSet<string> _shortNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>登錄業務實體及其儲存識別方式。</summary>
    /// <typeparam name="TEntity">實作 ABP 實體介面的類別。</typeparam>
    /// <param name="entityType">儲存與查詢使用的穩定短名。</param>
    /// <param name="businessKey">選填的業務單號取值函式。</param>
    /// <exception cref="ArgumentException">參數是介面型別，或短名未填或過長。</exception>
    /// <exception cref="InvalidOperationException">CLR 型別或短名已登錄。</exception>
    public void Add<TEntity>(string entityType, Func<TEntity, string?>? businessKey = null)
        where TEntity : class, IEntity
    {
        var type = typeof(TEntity);
        if (type.IsInterface)
        {
            throw new ArgumentException("里程碑登錄須指定實體類別。", nameof(TEntity));
        }

        if (string.IsNullOrWhiteSpace(entityType) || entityType.Length > MilestoneConsts.MaxEntityTypeLength)
        {
            throw new ArgumentException("實體類型短名未填或超過長度限制。", nameof(entityType));
        }

        if (_registrations.ContainsKey(type) || !_shortNames.Add(entityType))
        {
            throw new InvalidOperationException($"實體類型 {entityType} 或 CLR 型別 {type.FullName} 已登錄。");
        }

        _registrations.Add(type, new MilestoneEntityRegistration(
            entityType, businessKey is null ? null : entity => businessKey((TEntity)entity)));
    }

    /// <summary>取得所登錄的實體類型短名。</summary>
    /// <returns>依序數排序的實體類型短名。</returns>
    public IReadOnlyList<string> GetEntityTypes()
    {
        return _shortNames.Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>從執行階段型別及其基底類別尋找對應實體登錄。</summary>
    /// <param name="entity">要辨識的業務實體。</param>
    /// <returns>對應的識別方式。</returns>
    /// <exception cref="AbpValidationException">實體類型未登錄。</exception>
    internal MilestoneEntityRegistration GetRegistration(IEntity entity)
    {
        for (var type = entity.GetType(); type is not null; type = type.BaseType)
        {
            if (_registrations.TryGetValue(type, out var registration))
            {
                return registration;
            }
        }

        throw MilestoneInput.Invalid($"未登錄實體型別 {entity.GetType().FullName}。", nameof(entity));
    }
}

/// <summary>保存實體類型短名及業務單號解析規則。</summary>
/// <param name="EntityType">實體類型的穩定短名。</param>
/// <param name="BusinessKey">選填的業務單號取值函式。</param>
internal sealed record MilestoneEntityRegistration(string EntityType, Func<IEntity, string?>? BusinessKey);
