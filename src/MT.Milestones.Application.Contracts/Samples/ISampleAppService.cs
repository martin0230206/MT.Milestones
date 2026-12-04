using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace MT.Milestones.Samples;

public interface ISampleAppService : IApplicationService
{
    Task<SampleDto> GetAsync();

    Task<SampleDto> GetAuthorizedAsync();
}
