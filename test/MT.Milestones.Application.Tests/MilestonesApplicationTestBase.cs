using Volo.Abp.Modularity;

namespace MT.Milestones;

/* Inherit from this class for your application layer tests.
 * See SampleAppService_Tests for example.
 */
public abstract class MilestonesApplicationTestBase<TStartupModule> : MilestonesTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
