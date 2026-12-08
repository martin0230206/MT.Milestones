using MT.Milestones.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace MT.Milestones.Permissions;

/// <summary>向 ABP 權限管理註冊業務里程碑及其唯讀查閱權限。</summary>
public class MilestonesPermissionDefinitionProvider : PermissionDefinitionProvider
{
    /// <summary>定義角色管理者可授予的查閱權限。</summary>
    /// <param name="context">目前的 ABP 權限定義登錄內容。</param>
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            MilestonesPermissions.GroupName, LocalizableString.Create<MilestonesResource>("Permission:Milestones"));
        group.AddPermission(
            MilestonesPermissions.View, LocalizableString.Create<MilestonesResource>("Permission:Milestones.View"));
        group.AddPermission(
            MilestonesPermissions.JobRuns.View,
            LocalizableString.Create<MilestonesResource>("Permission:Milestones.JobRuns.View"));
    }
}
