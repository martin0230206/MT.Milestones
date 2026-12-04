using System;
using System.Threading;
using System.Threading.Tasks;

namespace MT.Milestones;

/// <summary>供資料存取層實作只追加及目前租戶的查閱作業。</summary>
public interface IMilestoneRepository : IMilestoneReader
{
    /// <summary>將新紀錄附加至目前工作單元，由該工作單元提交。</summary>
    /// <param name="milestone">已通過驗證的新紀錄。</param>
    /// <param name="cancellationToken">呼叫端的取消權杖。</param>
    /// <returns>完成登錄待持久化紀錄的工作。</returns>
    /// <exception cref="OperationCanceledException">呼叫端取消作業。</exception>
    Task AddAsync(Milestone milestone, CancellationToken cancellationToken = default);
}
