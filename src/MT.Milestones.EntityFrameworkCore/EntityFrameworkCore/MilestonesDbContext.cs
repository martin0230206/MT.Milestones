using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;

namespace MT.Milestones.EntityFrameworkCore;

[ConnectionStringName(MilestonesDbProperties.ConnectionStringName)]
public class MilestonesDbContext : AbpDbContext<MilestonesDbContext>, IMilestonesDbContext
{
    /* Add DbSet for each Aggregate Root here. Example:
     * public DbSet<Question> Questions { get; set; }
     */

    public MilestonesDbContext(DbContextOptions<MilestonesDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ConfigureMilestones();
    }
}
