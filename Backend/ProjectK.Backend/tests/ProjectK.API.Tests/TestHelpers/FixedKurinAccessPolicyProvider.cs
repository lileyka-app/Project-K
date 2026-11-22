using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.API.Tests.TestHelpers;

/// <summary>A policy provider holding whatever policy the test last set — the defaults unless told.</summary>
public sealed class FixedKurinAccessPolicyProvider : IKurinAccessPolicyReader
{
    public KurinAccessPolicyModel Policy { get; set; } = KurinAccessPolicyModel.Default;

    public Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default) => Task.FromResult(Policy);

    public void Invalidate()
    {
    }
}
