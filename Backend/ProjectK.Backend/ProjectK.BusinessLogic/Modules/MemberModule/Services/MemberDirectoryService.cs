using MediatR;
using ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Services;

/// <summary>
/// What the member module answers through its door: people found by key, account, e-mail or card code,
/// their ступені, відзначення and перестороги, and the people a roster import creates and invites.
/// </summary>
internal sealed class MemberDirectoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly ISender _sender;

    public MemberDirectoryService(IUnitOfWork unitOfWork, IBlobReadLinkService links, ISender sender)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _sender = sender;
    }

    public Task<bool> ExistsAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.ExistsAsync(memberKey, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.ExistsByEmailAsync(email, cancellationToken);

    public Task<MemberCardModel?> FindByPublicIdAsync(string publicId, CancellationToken cancellationToken = default)
        => string.IsNullOrWhiteSpace(publicId)
            ? Task.FromResult<MemberCardModel?>(null)
            : _unitOfWork.Members.GetCardByPublicIdAsync(
                publicId.Trim().ToUpperInvariant(), cancellationToken);

    public Task<MemberSummaryModel?> FindAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetSummaryByKeyAsync(memberKey, cancellationToken);

    public Task<MemberSummaryModel?> FindByAccountAsync(Guid userKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetSummaryByUserKeyAsync(userKey, cancellationToken);

    public Task<Guid?> FindAccountKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetUserKeyByMemberAsync(memberKey, cancellationToken);

    public async Task<IReadOnlyCollection<PlastLevel>> GetLevelsAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        var member = await _unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken);
        return member?.PlastLevelHistory.Where(h => !h.AwaitsConfirmation).Select(h => h.PlastLevel).ToList() ?? [];
    }

    public async Task<CurrentPlastLevelModel?> GetCurrentPlastLevelAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        var member = await _unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken);
        var counted = member?.PlastLevelHistory.Where(h => !h.AwaitsConfirmation).ToList() ?? [];
        if (PlastLadderRules.Highest(counted.Select(h => h.PlastLevel)) is not { } highest)
        {
            return null;
        }

        var entry = counted.First(h => h.PlastLevel == highest);
        if (highest == PlastLevel.Starshoplastun
            && PlastLevelCatalogRules.CarriedSkob(counted.Select(h => h.PlastLevel)) is { } skob)
        {
            var skobEntry = counted.First(h => h.PlastLevel == skob);
            return new CurrentPlastLevelModel(highest, PlastLevelCatalogRules.CatalogId(skob, skobEntry.IsPlastunka), skob);
        }

        return new CurrentPlastLevelModel(highest, PlastLevelCatalogRules.CatalogId(highest, entry.IsPlastunka));
    }

    public Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetWaitingLevelsAsync(memberKeys, cancellationToken);

    public async Task<string?> GetPublicIdAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken))?.PublicId;

    public async Task<DateOnly?> GetDateOfBirthAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken))?.DateOfBirth is { } born && born != default ? born : null;

    public async Task<IReadOnlyList<ConfirmedAwardModel>> GetConfirmedAwardsAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.MemberAwards.GetByMemberKeyAsync(memberKey, cancellationToken))
            .Where(a => a.Status == BadgeProgressStatus.Confirmed)
            .OrderByDescending(a => a.DateAcquired)
            .Select(a => new ConfirmedAwardModel(a.Level, a.CatalogId, a.DateAcquired))
            .ToList();

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetByKeysAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetSummariesByKeysAsync(memberKeys, cancellationToken);

    public async Task<IReadOnlyCollection<WarningModel>> GetActiveWarningsInKurinAsync(
        Guid kurinKey,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
        => (await _unitOfWork.MemberWarnings.GetActiveByKurinKeyAsync(kurinKey, nowUtc, cancellationToken))
            .Select(w => new WarningModel(w.MemberKey, w.Level, w.IssuedAtUtc))
            .ToList();

    public async Task<IReadOnlyDictionary<Guid, MemberLookupDto>> GetLookupsAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
        => memberKeys.Count == 0
            ? new Dictionary<Guid, MemberLookupDto>()
            : (await _unitOfWork.Members.GetManyAsync(memberKeys, cancellationToken))
                .ToDictionary(member => member.MemberKey, member => member.ToLookupDto(_links));

    public Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(
        IReadOnlyCollection<string> emails,
        IReadOnlyCollection<string> phoneNumbers,
        IReadOnlyCollection<string> lastNames,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Members.FindPossibleMatchesAsync(emails, phoneNumbers, lastNames, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetAllAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Members.GetAllSummariesAsync(cancellationToken);

    public async Task<Guid?> CreateImportedAsync(ImportedMemberModel person, CancellationToken cancellationToken = default)
    {
        var result = await _sender.Send(new UpsertMemberProfileCommand
        {
            MemberKey = Guid.Empty,
            KurinKey = person.KurinKey,
            GroupKey = person.GroupKey,
            FirstName = person.FirstName,
            MiddleName = person.MiddleName,
            LastName = person.LastName,
            Email = person.Email,
            PhoneNumber = person.PhoneNumber,
            DateOfBirth = person.DateOfBirth,
            Address = person.Address,
            School = person.School,
            PlastLevelHistories = person.PlastLevelHistories.ToList()
        }, cancellationToken);

        return result.Type == ResultType.Success && result.Data is not null
            ? result.Data.MemberKey
            : null;
    }

    public Task<ServiceResult<MemberAccountInvitationModel>> InviteImportedAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => _sender.Send(new ProvisionMemberAccountCommand(memberKey), cancellationToken);
}
