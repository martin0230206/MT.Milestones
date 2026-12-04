using MT.Milestones.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace MT.Milestones.Web.Pages;

/* Inherit your PageModel classes from this class.
 */
public abstract class MilestonesPageModel : AbpPageModel
{
    protected MilestonesPageModel()
    {
        LocalizationResourceType = typeof(MilestonesResource);
        ObjectMapperContext = typeof(MilestonesWebModule);
    }
}
