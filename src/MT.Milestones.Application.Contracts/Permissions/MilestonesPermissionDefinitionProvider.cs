using MT.Milestones.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace MT.Milestones.Permissions;

public class MilestonesPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(MilestonesPermissions.GroupName, L("Permission:Milestones"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<MilestonesResource>(name);
    }
}
