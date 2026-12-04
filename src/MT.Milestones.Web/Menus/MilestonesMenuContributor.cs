using System.Threading.Tasks;
using Volo.Abp.UI.Navigation;

namespace MT.Milestones.Web.Menus;

public class MilestonesMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
    }

    private Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        //Add main menu items.
        context.Menu.AddItem(new ApplicationMenuItem(MilestonesMenus.Prefix, displayName: "Milestones", "~/Milestones", icon: "fa fa-globe"));

        return Task.CompletedTask;
    }
}
