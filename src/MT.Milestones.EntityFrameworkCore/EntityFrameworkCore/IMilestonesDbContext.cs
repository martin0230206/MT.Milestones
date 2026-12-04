using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace MT.Milestones.EntityFrameworkCore;

[ConnectionStringName(MilestonesDbProperties.ConnectionStringName)]
public interface IMilestonesDbContext : IEfCoreDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * DbSet<Question> Questions { get; }
     */
}
