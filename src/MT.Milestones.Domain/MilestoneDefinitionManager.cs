using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp.Localization;

namespace MT.Milestones;

/// <summary>由已登錄提供者延遲載入定義，並在查閱時依目前語系取顯示文字。</summary>
internal sealed class MilestoneDefinitionManager : IMilestoneDefinitionManager
{
    private readonly Lazy<DefinitionContext> _definitions;
    private readonly IStringLocalizerFactory _localizerFactory;

    /// <summary>建立第一次使用時會解析定義的管理服務。</summary>
    /// <param name="options">使用端登錄的定義提供者類型。</param>
    /// <param name="scopeFactory">為定義提供者建立依賴注入範圍的工廠。</param>
    /// <param name="localizerFactory">依目前語系解析顯示文字的工廠。</param>
    public MilestoneDefinitionManager(
        IOptions<MilestoneOptions> options,
        IServiceScopeFactory scopeFactory,
        IStringLocalizerFactory localizerFactory)
    {
        _localizerFactory = localizerFactory;
        _definitions = new Lazy<DefinitionContext>(() =>
        {
            using var scope = scopeFactory.CreateScope();
            var context = new DefinitionContext();
            foreach (var providerType in options.Value.DefinitionProviders)
            {
                var provider = (MilestoneDefinitionProvider)scope.ServiceProvider.GetRequiredService(providerType);
                provider.Define(context);
            }

            return context;
        });
    }

    /// <inheritdoc />
    public bool IsDefined(string entityType, string name)
    {
        return _definitions.Value.FindGroup(entityType)?.TryGetDefinition(name, out _) == true;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetNames(string entityType)
    {
        return _definitions.Value.FindGroup(entityType)?.GetNames() ?? [];
    }

    /// <inheritdoc />
    public string GetDisplayName(string entityType, string name)
    {
        if (_definitions.Value.FindGroup(entityType)?.TryGetDefinition(name, out var displayName) != true ||
            displayName is null)
        {
            return name;
        }

        var localized = displayName.Localize(_localizerFactory);
        return localized.ResourceNotFound ? name : localized.Value;
    }

    /// <summary>依短名組織單次載入的里程碑定義群組。</summary>
    private sealed class DefinitionContext : IMilestoneDefinitionContext
    {
        private readonly Dictionary<string, MilestoneDefinitionGroup> _groups = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public MilestoneDefinitionGroup AddGroup(string entityType)
        {
            if (string.IsNullOrWhiteSpace(entityType) || entityType.Length > MilestoneConsts.MaxEntityTypeLength)
            {
                throw new ArgumentException("定義群組的實體類型短名未填或超過長度限制。", nameof(entityType));
            }

            var group = new MilestoneDefinitionGroup(entityType);
            if (!_groups.TryAdd(entityType, group))
            {
                throw new InvalidOperationException($"實體類型 {entityType} 已有里程碑定義群組。");
            }

            return group;
        }

        /// <summary>依實體短名尋找里程碑群組。</summary>
        /// <param name="entityType">要查詢的實體短名。</param>
        /// <returns>已登錄群組，若不存在則為空。</returns>
        public MilestoneDefinitionGroup? FindGroup(string entityType)
        {
            return _groups.GetValueOrDefault(entityType);
        }
    }
}
