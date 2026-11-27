using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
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

/// <summary>
/// Reads a kurin's policy from its record, cached for a minute under
/// <see cref="BackendCacheRules.KurinAccessPolicyReads"/>. A document it cannot read gives the
/// defaults and a warning in the log, never a failed request.
/// </summary>
internal sealed class KurinAccessPolicyService : IKurinAccessPolicyService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBackendCacheService _cache;
    private readonly ILogger<KurinAccessPolicyService> _logger;

    public KurinAccessPolicyService(IUnitOfWork unitOfWork, IBackendCacheService cache, ILogger<KurinAccessPolicyService> logger)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
    }

    public Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return _cache.GetOrCreateAsync(
            BackendCacheRules.KurinAccessPolicyReads,
            kurinKey.ToString(),
            token => ReadAsync(kurinKey, token),
            cancellationToken);
    }

    public void Invalidate()
    {
        _cache.Invalidate(BackendCacheRules.KurinAccessPolicyReads);
    }

    private async Task<KurinAccessPolicyModel> ReadAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
        return KurinAccessPolicyModel.Read(
            kurin?.AccessPolicy,
            problem => _logger.LogWarning("Access policy of kurin {KurinKey}: {Problem}", kurinKey, problem));
    }
}
