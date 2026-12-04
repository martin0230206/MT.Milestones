using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace MT.Milestones;

/// <summary>驗證記錄請求並依操作結果選擇合適的 ABP 交易範圍。</summary>
/// <param name="repository">用於追加新紀錄的儲存服務。</param>
/// <param name="definitions">用於驗證是否可寫入指定名稱的定義查詢。</param>
/// <param name="options">業務實體與里程碑選項。</param>
/// <param name="unitOfWorkManager">控制目前與獨立交易的工作單元服務。</param>
/// <param name="guidGenerator">產生里程碑自己的識別碼。</param>
/// <param name="clock">取得業務操作時間的 ABP 時鐘。</param>
/// <param name="currentUser">提供目前使用者的身分資訊。</param>
/// <param name="currentTenant">提供目前租戶的識別碼。</param>
/// <param name="correlationIdProvider">提供目前作業的關聯識別碼。</param>
/// <param name="logger">記錄失敗里程碑持久化問題的技術日誌。</param>
internal sealed class MilestoneRecorder(
    IMilestoneRepository repository,
    IMilestoneDefinitionManager definitions,
    IOptions<MilestoneOptions> options,
    IUnitOfWorkManager unitOfWorkManager,
    IGuidGenerator guidGenerator,
    IClock clock,
    ICurrentUser currentUser,
    ICurrentTenant currentTenant,
    ICorrelationIdProvider correlationIdProvider,
    ILogger<MilestoneRecorder> logger) : IMilestoneRecorder
{
    /// <inheritdoc />
    public async Task RecordAsync<TEntity>(
        TEntity entity,
        string name,
        object? data = null,
        string? summary = null,
        string? actor = null,
        MilestoneOutcome outcome = MilestoneOutcome.Success,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (outcome is not (MilestoneOutcome.Success or MilestoneOutcome.Information))
        {
            throw MilestoneInput.Invalid("此操作只能保存成功或資訊結果。", nameof(outcome));
        }

        var milestone = BuildMilestone(entity, name, outcome, data, summary, actor);
        await AppendInCurrentTransactionAsync(milestone, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RecordRejectionAsync<TEntity>(
        TEntity entity,
        string name,
        string reasonCode,
        string summary,
        MilestoneRejectionDetails? details = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        MilestoneInput.Required(reasonCode, MilestoneConsts.MaxReasonCodeLength, nameof(reasonCode));
        MilestoneInput.Required(summary, MilestoneConsts.MaxSummaryLength, nameof(summary));
        ValidateRejectionDetails(details);

        var rejection = new MilestoneRejectionData(MilestoneRejectionData.CurrentVersion, reasonCode, details);
        var milestone = BuildMilestone(entity, name, MilestoneOutcome.Rejected, rejection, summary, actor: null);
        await AppendInCurrentTransactionAsync(milestone, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RecordFailureAsync<TEntity>(
        TEntity entity,
        string name,
        Exception exception,
        object? data = null,
        string? summary = null,
        string? actor = null,
        CancellationToken cancellationToken = default)
        where TEntity : class, IEntity
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(exception);

        var milestone = BuildMilestone(
            entity, name, MilestoneOutcome.Failure, data, summary ?? exception.GetType().Name, actor);

        try
        {
            using var unitOfWork = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            await repository.AddAsync(milestone, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
        }
        catch (Exception storageException) when (storageException is not OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            logger.LogError(storageException, "寫入實體類型 {EntityType} 的失敗里程碑 {MilestoneName} 時發生錯誤。",
                milestone.EntityType, milestone.Name);
        }
    }

    /// <summary>加入目前的工作單元，若沒有則開啟交易並提交紀錄。</summary>
    /// <param name="milestone">要追加的已驗證里程碑。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>完成登錄的工作。如果自建交易，會在完成前提交。</returns>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    private async Task AppendInCurrentTransactionAsync(Milestone milestone, CancellationToken cancellationToken)
    {
        using var unitOfWork = unitOfWorkManager.Begin(isTransactional: true);
        await repository.AddAsync(milestone, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
    }

    /// <summary>驗證選填拒絕明細的狀態碼及來源識別碼。</summary>
    /// <param name="details">呼叫端指定的選填明細。</param>
    /// <exception cref="AbpValidationException">HTTP 狀態碼超出範圍，或識別碼是空白或過長。</exception>
    private static void ValidateRejectionDetails(MilestoneRejectionDetails? details)
    {
        if (details is null)
        {
            return;
        }

        if (details.HttpStatusCode is < 100 or > 599)
        {
            throw MilestoneInput.Invalid("HTTP 狀態碼須介於 100 至 599。", nameof(details.HttpStatusCode));
        }

        ValidateRejectionIdentifier(details.ResponseId, nameof(details.ResponseId));
        ValidateRejectionIdentifier(details.OperationId, nameof(details.OperationId));
        ValidateRejectionIdentifier(details.AttemptId, nameof(details.AttemptId));
    }

    /// <summary>來源識別碼可省略，提供時須有內容並符合長度限制。</summary>
    /// <param name="identifier">選填識別碼的值。</param>
    /// <param name="memberName">驗證結果中使用的欄位名稱。</param>
    /// <exception cref="AbpValidationException">提供的識別碼為空白或過長。</exception>
    private static void ValidateRejectionIdentifier(string? identifier, string memberName)
    {
        if (identifier is not null)
        {
            MilestoneInput.Required(identifier, MilestoneConsts.MaxRejectionIdentifierLength, memberName);
        }
    }

    /// <summary>在進入儲存階段前驗證輸入，並擷取目前工作環境的資訊。</summary>
    /// <param name="entity">要記錄的業務實體。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="outcome">已選定的操作結果。</param>
    /// <param name="data">選填的附加資料。</param>
    /// <param name="summary">選填且可顯示的摘要。</param>
    /// <param name="actor">未登入時可用的操作者名稱。</param>
    /// <returns>尚未追加的完整里程碑。</returns>
    /// <exception cref="ArgumentNullException">實體為空。</exception>
    /// <exception cref="AbpValidationException">實體未登錄、名稱未定義或欄位超出限制。</exception>
    private Milestone BuildMilestone(
        IEntity entity,
        string name,
        MilestoneOutcome outcome,
        object? data,
        string? summary,
        string? actor)
    {
        ArgumentNullException.ThrowIfNull(entity);
        MilestoneInput.Required(name, MilestoneConsts.MaxNameLength, nameof(name));

        var registration = options.Value.Entities.GetRegistration(entity);
        if (!definitions.IsDefined(registration.EntityType, name))
        {
            throw MilestoneInput.Invalid($"實體類型 {registration.EntityType} 未定義里程碑 {name}。", nameof(name));
        }

        var entityId = MilestoneEntityId.Format(entity);
        var businessKey = MilestoneInput.Optional(
            registration.BusinessKey?.Invoke(entity), MilestoneConsts.MaxBusinessKeyLength, "businessKey");
        var actorUserId = currentUser.IsAuthenticated ? currentUser.Id : null;
        var actorName = currentUser.IsAuthenticated ? currentUser.UserName : actor;
        MilestoneInput.Optional(actorName, MilestoneConsts.MaxActorLength, nameof(actor));
        var correlationId = MilestoneInput.Optional(
            correlationIdProvider.Get(), MilestoneConsts.MaxCorrelationIdLength, "correlationId");
        MilestoneInput.Optional(summary, MilestoneConsts.MaxSummaryLength, nameof(summary));

        return new Milestone(
            guidGenerator.Create(),
            currentTenant.Id,
            registration.EntityType,
            entityId,
            businessKey,
            name,
            outcome,
            clock.Now,
            actorUserId,
            actorName,
            correlationId,
            summary,
            SerializeData(data));
    }

    /// <summary>以 .NET JSON 序列化附加資料並驗證其 UTF-8 大小。</summary>
    /// <param name="data">選填的附加資料。</param>
    /// <returns>可儲存的 JSON。未傳值時回傳空值。</returns>
    /// <exception cref="AbpValidationException">資料無法序列化或超出位元組限制。</exception>
    private static string? SerializeData(object? data)
    {
        if (data is null)
        {
            return null;
        }

        string json;
        try
        {
            json = JsonSerializer.Serialize(data);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            throw MilestoneInput.Invalid("附加資料無法序列化成 JSON。", nameof(data));
        }

        if (Encoding.UTF8.GetByteCount(json) > MilestoneConsts.MaxDataUtf8Bytes)
        {
            throw MilestoneInput.Invalid(
                $"附加 JSON 資料不得超過 {MilestoneConsts.MaxDataUtf8Bytes} 個 UTF-8 位元組。", nameof(data));
        }

        return json;
    }
}
