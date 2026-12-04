using MT.Milestones.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace MT.Milestones;

public abstract class MilestonesController : AbpControllerBase
{
    protected MilestonesController()
    {
        LocalizationResource = typeof(MilestonesResource);
    }
}
