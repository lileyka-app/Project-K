using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The one place code asks what a kurin has set in «Права й видимість». Nothing else reads
/// <c>Kurin.AccessPolicy</c>.
/// </summary>
internal interface IKurinAccessPolicyService
{
    /// <summary>The kurin's policy; the defaults when it has set nothing or is not there.</summary>
    Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Drops every cached policy, so a save is seen by the next request.</summary>
    void Invalidate();
}
