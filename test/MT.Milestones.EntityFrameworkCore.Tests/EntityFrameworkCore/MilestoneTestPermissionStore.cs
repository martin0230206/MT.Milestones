using System.Threading.Tasks;
using MT.Milestones.Permissions;
using Volo.Abp.Authorization.Permissions;

namespace MT.Milestones.EntityFrameworkCore;

/// <summary>只向指定測試角色回報查閱權限，由 ABP 授權流程讀取。</summary>
internal sealed class MilestoneTestPermissionStore : IPermissionStore
{
    /// <summary>獲授予里程碑查閱權限的測試角色。</summary>
    public const string GrantedRole = "milestones-reader";

    /// <inheritdoc />
    public Task<bool> IsGrantedAsync(string name, string providerName, string providerKey)
    {
        return Task.FromResult(
            name == MilestonesPermissions.View &&
            providerName == RolePermissionValueProvider.ProviderName &&
            providerKey == GrantedRole);
    }

    /// <inheritdoc />
    public async Task<MultiplePermissionGrantResult> IsGrantedAsync(
        string[] names, string providerName, string providerKey)
    {
        var result = new MultiplePermissionGrantResult(names);
        foreach (var name in names)
        {
            result.Result[name] = await IsGrantedAsync(name, providerName, providerKey)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Undefined;
        }

        return result;
    }
}
