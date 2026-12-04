using MT.Milestones.Localization;
using Volo.Abp.Application.Services;

namespace MT.Milestones;

public abstract class MilestonesAppService : ApplicationService
{
    protected MilestonesAppService()
    {
        LocalizationResource = typeof(MilestonesResource);
        ObjectMapperContext = typeof(MilestonesApplicationModule);
    }
}
