using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>在目前工作單元透過 EF Core 追加或查閱里程碑。</summary>
/// <param name="dbContextProvider">解析目前工作單元使用的資料內容。</param>
/// <param name="currentTenant">限定查閱範圍的目前租戶。</param>
internal sealed class EfCoreMilestoneRepository(
    IDbContextProvider<IMilestonesDbContext> dbContextProvider,
    ICurrentTenant currentTenant) : IMilestoneRepository
{
    /// <inheritdoc />
    public async Task AddAsync(Milestone milestone, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var dbContext = await dbContextProvider.GetDbContextAsync();
        await dbContext.Milestones.AddAsync(milestone, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<string>> GetRecordedEntityTypesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = await GetTenantQueryAsync();
        return await query.Select(item => item.EntityType).Distinct().ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Milestone>> GetTimelineAsync(
        string entityType,
        string entityId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = await GetTenantQueryAsync();
        return await query.Where(item => item.EntityType == entityType && item.EntityId == entityId)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Milestone>> GetTimelineByBusinessKeyAsync(
        string entityType,
        string businessKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var query = await GetTenantQueryAsync();
        return await query.Where(item => item.EntityType == entityType && item.BusinessKey == businessKey)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>明確限定目前租戶範圍，宿主只查詢租戶識別碼為空的紀錄。</summary>
    /// <returns>限定租戶且關閉變更追蹤的 EF Core 查詢。</returns>
    private async Task<IQueryable<Milestone>> GetTenantQueryAsync()
    {
        var tenantId = currentTenant.Id;
        var dbContext = await dbContextProvider.GetDbContextAsync();
        return dbContext.Milestones.AsNoTracking().Where(item => item.TenantId == tenantId);
    }
}
