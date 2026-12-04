using Volo.Abp.Modularity;

namespace MT.Milestones;

/* Inherit from this class for your domain layer tests.
 * See SampleManager_Tests for example.
 */
public abstract class MilestonesDomainTestBase<TStartupModule> : MilestonesTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
