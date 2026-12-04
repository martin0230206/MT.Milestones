using System;
using System.Text.Json;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace MT.Milestones;

/// <summary>表示只能追加的一筆業務里程碑。</summary>
public class Milestone : Entity<Guid>, IMultiTenant
{
    /// <summary>取得紀錄所屬租戶。宿主紀錄的值為空。</summary>
    public Guid? TenantId { get; private set; }

    /// <summary>取得登錄的實體類型短名。</summary>
    public string EntityType { get; private set; } = null!;

    /// <summary>取得以固定格式保存的實體識別值。</summary>
    public string EntityId { get; private set; } = null!;

    /// <summary>取得可用於串起歷程的業務單號。</summary>
    public string? BusinessKey { get; private set; }

    /// <summary>取得紀錄當時的里程碑定義名稱。</summary>
    public string Name { get; private set; } = null!;

    /// <summary>取得此業務操作的結果。</summary>
    public MilestoneOutcome Outcome { get; private set; }

    /// <summary>取得宿主 ABP 時鐘記錄的發生時間。</summary>
    public DateTime OccurredAt { get; private set; }

    /// <summary>取得已登入操作者的使用者識別碼。</summary>
    public Guid? ActorUserId { get; private set; }

    /// <summary>取得使用者名稱或未登入時由呼叫端指定的操作者名稱。</summary>
    public string? Actor { get; private set; }

    /// <summary>取得目前作業的 ABP 關聯識別碼。</summary>
    public string? CorrelationId { get; private set; }

    /// <summary>取得可顯示摘要或原業務例外的類型名稱。</summary>
    public string? Summary { get; private set; }

    /// <summary>取得受大小限制的附加 JSON 資料。</summary>
    public string? Data { get; private set; }

    /// <summary>讀取已保存的結構化業務拒絕資訊。</summary>
    /// <returns>原因代碼與選填拒絕明細。若無可讀取的拒絕資訊，兩者皆為空。</returns>
    public (string? ReasonCode, MilestoneRejectionDetails? Details) GetRejection()
    {
        if (Outcome != MilestoneOutcome.Rejected || string.IsNullOrEmpty(Data))
        {
            return default;
        }

        try
        {
            var rejection = JsonSerializer.Deserialize<MilestoneRejectionData>(Data);
            return rejection is { Version: MilestoneRejectionData.CurrentVersion } &&
                   !string.IsNullOrWhiteSpace(rejection.ReasonCode)
                ? (rejection.ReasonCode, rejection.Details)
                : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>供資料存取層還原已儲存的紀錄。</summary>
    protected Milestone()
    {
    }

    /// <summary>以已驗證的欄位建立待追加的紀錄。</summary>
    /// <param name="id">里程碑識別碼。</param>
    /// <param name="tenantId">紀錄所屬租戶。</param>
    /// <param name="entityType">登錄的實體類型短名。</param>
    /// <param name="entityId">已格式化的實體識別值。</param>
    /// <param name="businessKey">選填的業務單號。</param>
    /// <param name="name">已定義的里程碑名稱。</param>
    /// <param name="outcome">操作結果。</param>
    /// <param name="occurredAt">操作發生的時間。</param>
    /// <param name="actorUserId">已登入操作者的使用者識別碼。</param>
    /// <param name="actor">使用者或系統操作者名稱。</param>
    /// <param name="correlationId">目前作業的關聯識別碼。</param>
    /// <param name="summary">可顯示的摘要。</param>
    /// <param name="data">已序列化的附加 JSON 資料。</param>
    internal Milestone(
        Guid id,
        Guid? tenantId,
        string entityType,
        string entityId,
        string? businessKey,
        string name,
        MilestoneOutcome outcome,
        DateTime occurredAt,
        Guid? actorUserId,
        string? actor,
        string? correlationId,
        string? summary,
        string? data) : base(id)
    {
        TenantId = tenantId;
        EntityType = entityType;
        EntityId = entityId;
        BusinessKey = businessKey;
        Name = name;
        Outcome = outcome;
        OccurredAt = occurredAt;
        ActorUserId = actorUserId;
        Actor = actor;
        CorrelationId = correlationId;
        Summary = summary;
        Data = data;
    }
}
