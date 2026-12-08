using System.Threading.Tasks;
using MT.Milestones.Localization;
using MT.Milestones.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.UI.Navigation;

namespace MT.Milestones.Web.Menus;

/// <summary>
/// 將業務里程碑和排程執行紀錄加入 ABP 主選單的管理群組。
/// </summary>
public class MilestonesMenuContributor : IMenuContributor
{
    /// <summary>
    /// 以本地化名稱和各頁所需的查閱權限註冊管理選單。
    /// </summary>
    /// <param name="context">ABP 正在建構的選單及本地化服務。</param>
    /// <returns>代表選單設定作業完成的工作。</returns>
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            var localizer = context.GetLocalizer<MilestonesResource>();
            var administration = context.Menu.GetAdministration();
            administration.AddItem(
                new ApplicationMenuItem(MilestonesMenus.Timeline, localizer["Menu:Milestones"], url: "~/Milestones")
                    .RequirePermissions(MilestonesPermissions.View));
            administration.AddItem(
                new ApplicationMenuItem(MilestonesMenus.JobRuns, localizer["Menu:MilestoneJobRuns"], url: "~/Milestones/JobRuns")
                    .RequirePermissions(MilestonesPermissions.JobRuns.View));
        }

        return Task.CompletedTask;
    }
}
