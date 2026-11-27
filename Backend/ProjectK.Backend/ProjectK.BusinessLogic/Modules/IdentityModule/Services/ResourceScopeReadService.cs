using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The two scope answers that are decisions rather than stored facts: which гуртки an account leads
/// and whether a person counts as a senior. It reads the facts from <c>IResourceScopeRepository</c>
/// and applies <c>LedGroupRules</c> and <c>SeniorStandingRules</c>, so every module asks here and
/// none repeats the rule.
/// </summary>
internal interface IResourceScopeReadService
{
    /// <summary>
    /// Groups the user leads in this kurin: active гуртковий offices, explicit mentor assignments
    /// (legacy) and the group they are a member of. This is the "own groups" scope tier.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetLedGroupKeysAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the person a resource is about stands in a УСП or УПС kurin now and is no longer a
    /// юнак anywhere — no open юнацьке membership in an УПЮ kurin. False for a resource that is not
    /// about a person.
    /// </summary>
    Task<bool> StandsInSeniorKurinAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Asks <see cref="IResourceScopeRepository"/> for what is stored and decides with
/// <see cref="LedGroupRules"/> and <see cref="SeniorStandingRules"/>. Every module that needs the
/// "own groups" tier or the senior line comes here, so the rule lives once and the SQL decides nothing.
/// </summary>
internal sealed class ResourceScopeReadService : IResourceScopeReadService
{
    private readonly IResourceScopeRepository _repository;

    public ResourceScopeReadService(IUnitOfWork unitOfWork)
    {
        _repository = unitOfWork.ResourceScopes;
    }

    public async Task<IReadOnlyCollection<Guid>> GetLedGroupKeysAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => LedGroupRules.LedGroupKeys(await _repository.GetLedGroupSourcesAsync(userKey, kurinKey, cancellationToken));

    public async Task<bool> StandsInSeniorKurinAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default)
        => SeniorStandingRules.StandsInSeniorKurin(
            await _repository.GetOpenMembershipUladsAsync(resourceType, resourceKey, cancellationToken));
}
