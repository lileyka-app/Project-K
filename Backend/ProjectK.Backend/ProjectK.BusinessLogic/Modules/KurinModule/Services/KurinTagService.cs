using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// What the kurin module tells others about its tags: whether the kurin uses them, which it has, who
/// carries them, and how far the current viewer sees who carries one. Tags are the kurin's, so the
/// kurin answers all of it.
/// </summary>
internal interface IKurinTagService
{
    /// <summary>Whether the kurin has tags on, its default filled in; false when there is no such kurin.</summary>
    Task<bool> IsEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// How far the current viewer sees tags on others in the kurin: the whole kurin for whoever manages
    /// them, otherwise the kurin's <c>SeeTags</c> row; nobody while tags are off. One's own tags are not
    /// counted here.
    /// </summary>
    Task<CapabilityScope> GetCarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags, by name, whether tags are on or not.</summary>
    Task<IReadOnlyList<KurinTagSummaryModel>> GetTagsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags one person carries now.</summary>
    Task<IReadOnlyList<Guid>> GetTagKeysOfMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Everyone carrying each of these tags who is in its kurin now, by tag; a tag nobody carries maps
    /// to an empty list.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetCarriersAsync(
        IReadOnlyCollection<Guid> kurinTagKeys,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class KurinTagService : IKurinTagService
{
    private readonly IKurinTagVisibilityService _visibility;
    private readonly IUnitOfWork _unitOfWork;

    public KurinTagService(IKurinTagVisibilityService visibility, IUnitOfWork unitOfWork)
    {
        _visibility = visibility;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> IsEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => (await _visibility.SettingsAsync(kurinKey, cancellationToken))?.Enabled == true;

    public Task<CapabilityScope> GetCarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => _visibility.CarrierScopeAsync(kurinKey, cancellationToken);

    public async Task<IReadOnlyList<KurinTagSummaryModel>> GetTagsAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.KurinTags.GetForKurinAsync(kurinKey, cancellationToken))
            .Select(tag => new KurinTagSummaryModel(tag.KurinTagKey, tag.Name, tag.ColorHex))
            .ToList();

    public async Task<IReadOnlyList<Guid>> GetTagKeysOfMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.KurinTags.GetAssignmentsAsync(kurinKey, [memberKey], cancellationToken))
            .Select(assignment => assignment.KurinTagKey)
            .ToList();

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetCarriersAsync(
        IReadOnlyCollection<Guid> kurinTagKeys,
        CancellationToken cancellationToken = default)
    {
        var carriers = new Dictionary<Guid, IReadOnlyList<Guid>>();
        foreach (var kurinTagKey in kurinTagKeys.Distinct())
        {
            carriers[kurinTagKey] = await _unitOfWork.KurinTags.GetMemberKeysAsync(kurinTagKey, cancellationToken);
        }

        return carriers;
    }
}
