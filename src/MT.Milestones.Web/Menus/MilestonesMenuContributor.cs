using System.Threading.Tasks;
using MT.Milestones.Localization;
using MT.Milestones.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.UI.Navigation;

namespace MT.Milestones.Web.Menus;

/// <summary>
/// 將業務里程碑查閱入口加入 ABP 主選單的管理群組。
/// </summary>
public class MilestonesMenuContributor : IMenuContributor
{
    /// <summary>
    /// 以本地化名稱與查閱權限要求註冊管理選單項目。
    /// </summary>
    /// <param name="context">ABP 正在建構的選單及本地化服務。</param>
    /// <returns>代表選單設定作業完成的工作。</returns>
    public Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            var localizer = context.GetLocalizer<MilestonesResource>();
            context.Menu.GetAdministration().AddItem(
                new ApplicationMenuItem(MilestonesMenus.Timeline, localizer["Menu:Milestones"], url: "~/Milestones")
                    .RequirePermissions(MilestonesPermissions.View));
        }

        return Task.CompletedTask;
    }
}
