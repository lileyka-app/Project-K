using ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Services;

/// <summary>
/// What the member module answers through its door: people found by key, account, e-mail or card code,
/// their ступені, відзначення and перестороги, and the people a roster import creates and invites.
/// </summary>
internal sealed class MemberDirectoryService(IUnitOfWork unitOfWork, IBlobReadLinkService links, ISender sender)
{
    public Task<bool> ExistsAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => unitOfWork.Members.ExistsAsync(memberKey, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
        => unitOfWork.Members.ExistsByEmailAsync(email, cancellationToken);

    public Task<MemberCardModel?> FindByPublicIdAsync(string publicId, CancellationToken cancellationToken = default)
        => string.IsNullOrWhiteSpace(publicId)
            ? Task.FromResult<MemberCardModel?>(null)
            : unitOfWork.Members.GetCardByPublicIdAsync(
                publicId.Trim().ToUpperInvariant(), cancellationToken);

    public Task<MemberSummaryModel?> FindAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetSummaryByKeyAsync(memberKey, cancellationToken);

    public Task<MemberSummaryModel?> FindByAccountAsync(Guid userKey, CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetSummaryByUserKeyAsync(userKey, cancellationToken);

    public Task<Guid?> FindAccountKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetUserKeyByMemberAsync(memberKey, cancellationToken);

    public async Task<IReadOnlyCollection<PlastLevel>> GetLevelsAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        var member = await unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken);
        return member?.PlastLevelHistory.Where(h => !h.AwaitsConfirmation).Select(h => h.PlastLevel).ToList() ?? [];
    }

    public async Task<CurrentPlastLevelModel?> GetCurrentPlastLevelAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        var member = await unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken);
        var counted = member?.PlastLevelHistory.Where(h => !h.AwaitsConfirmation).ToList() ?? [];
        if (PlastLevelRules.Highest(counted.Select(h => h.PlastLevel)) is not { } highest)
        {
            return null;
        }

        var entry = counted.First(h => h.PlastLevel == highest);
        if (highest == PlastLevel.Starshoplastun
            && PlastLevelRules.CarriedSkob(counted.Select(h => h.PlastLevel)) is { } skob)
        {
            var skobEntry = counted.First(h => h.PlastLevel == skob);
            return new CurrentPlastLevelModel(highest, PlastLevelRules.CatalogId(skob, skobEntry.IsPlastunka), skob);
        }

        return new CurrentPlastLevelModel(highest, PlastLevelRules.CatalogId(highest, entry.IsPlastunka));
    }

    public Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetWaitingLevelsAsync(memberKeys, cancellationToken);

    public async Task<string?> GetPublicIdAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken))?.PublicId;

    public async Task<DateOnly?> GetDateOfBirthAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await unitOfWork.Members.GetByKeyAsync(memberKey, cancellationToken))?.DateOfBirth is { } born && born != default ? born : null;

    public async Task<IReadOnlyList<ConfirmedAwardModel>> GetConfirmedAwardsAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (await unitOfWork.MemberAwards.GetByMemberKeyAsync(memberKey, cancellationToken))
            .Where(a => a.Status == BadgeProgressStatus.Confirmed)
            .OrderByDescending(a => a.DateAcquired)
            .Select(a => new ConfirmedAwardModel(a.Level, a.CatalogId, a.DateAcquired))
            .ToList();

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetByKeysAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetSummariesByKeysAsync(memberKeys, cancellationToken);

    public async Task<IReadOnlyCollection<WarningModel>> GetActiveWarningsInKurinAsync(
        Guid kurinKey,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
        => (await unitOfWork.MemberWarnings.GetActiveByKurinKeyAsync(kurinKey, nowUtc, cancellationToken))
            .Select(w => new WarningModel(w.MemberKey, w.Level, w.IssuedAtUtc))
            .ToList();

    public async Task<IReadOnlyDictionary<Guid, MemberLookupDto>> GetLookupsAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
        => memberKeys.Count == 0
            ? new Dictionary<Guid, MemberLookupDto>()
            : (await unitOfWork.Members.GetManyAsync(memberKeys, cancellationToken))
                .ToDictionary(member => member.MemberKey, member => member.ToLookupDto(links));

    public Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(
        IReadOnlyCollection<string> emails,
        IReadOnlyCollection<string> phoneNumbers,
        IReadOnlyCollection<string> lastNames,
        CancellationToken cancellationToken = default)
        => unitOfWork.Members.FindPossibleMatchesAsync(emails, phoneNumbers, lastNames, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetAllAsync(CancellationToken cancellationToken = default)
        => unitOfWork.Members.GetAllSummariesAsync(cancellationToken);

    public async Task<Guid?> CreateImportedAsync(ImportedMemberModel person, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new UpsertMemberProfileCommand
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
        => sender.Send(new ProvisionMemberAccountCommand(memberKey), cancellationToken);
}
