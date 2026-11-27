using ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <inheritdoc />
internal sealed class MembershipService : IMembershipDirectory
{
    private readonly IUnitOfWork _unitOfWork;

    public MembershipService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyCollection<MembershipDto>> GetForMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetForMembersAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetRecordsForMembersAsync(memberKeys, cancellationToken);

    public Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.CountForMemberAsync(memberKey, cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> GetCurrentKurinKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Memberships.GetActiveForMemberAsync(memberKey, cancellationToken))
            .Select(m => m.KurinKey)
            .Distinct()
            .ToList();

    public Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetMembersInKurinAsync(kurinKey, cancellationToken);

    public async Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(
        Guid kurinKey,
        MemberSelectionModel selection,
        CancellationToken cancellationToken = default)
        => selection.IsEmpty
            ? []
            : await _unitOfWork.Memberships.GetMembersInKurinAsync(kurinKey, selection, cancellationToken);

    public Task<KurinMemberModel?> FindInLatestKurinAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.FindInLatestKurinAsync(memberKey, cancellationToken);

    public Task<KurinMemberModel?> FindInYouthKurinAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.FindInYouthKurinAsync(memberKey, cancellationToken);

    public Task<KurinMemberModel?> FindInLatestKurinByAccountAsync(Guid userKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.FindInLatestKurinByAccountAsync(userKey, cancellationToken);

    public Task<KurinMemberModel?> FindInKurinByAccountAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.FindInKurinByAccountAsync(userKey, kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetKurinKeysForAccountAsync(
        Guid userKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetKurinKeysForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyCollection<MembershipDto>> GetCurrentForAccountAsync(
        Guid userKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetCurrentRecordsForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetCurrentForAccountsAsync(
        IReadOnlyCollection<Guid> userKeys,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetCurrentRecordsForAccountsAsync(userKeys, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetAccountKeysInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetAccountKeysInKurinAsync(kurinKey, cancellationToken);

    public Task<int> CountCurrentInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.CountCurrentInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, int>> CountCurrentInKurinsAsync(
        IReadOnlyCollection<Guid> kurinKeys,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.CountCurrentInKurinsAsync(kurinKeys, cancellationToken);

    public Task<IReadOnlyCollection<KurinMembershipModel>> GetInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Memberships.GetRecordsInKurinAsync(kurinKey, cancellationToken);

    public async Task<IReadOnlyCollection<MemberLookupDto>> GetLookupByKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => (await _unitOfWork.Memberships.GetMentorCandidatesAsync(kurinKey, cancellationToken))
            .Select(candidate => candidate.ToLookupDto())
            .ToList();
}
