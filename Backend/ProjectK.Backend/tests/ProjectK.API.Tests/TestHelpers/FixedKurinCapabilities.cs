using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.API.Tests.TestHelpers;

/// <summary>A policy provider holding whatever policy the test last set — the defaults unless told.</summary>
internal sealed class FixedKurinCapabilities : IKurinCapabilitiesService
{
    public KurinCapabilitiesModel Policy { get; set; } = KurinCapabilitiesModel.Default;

    public Task<KurinCapabilitiesModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default) => Task.FromResult(Policy);

    public void Invalidate()
    {
    }
}
