using Volo.Abp.Reflection;

namespace MT.Milestones.Permissions;

public class MilestonesPermissions
{
    public const string GroupName = "Milestones";

    public static string[] GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(MilestonesPermissions));
    }
}
