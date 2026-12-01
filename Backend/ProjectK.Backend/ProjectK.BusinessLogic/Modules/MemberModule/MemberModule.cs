using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule;

/// <summary>The member module's door: forwards to its directory service.</summary>
internal sealed class MemberModule(MemberDirectoryService directory) : IMemberModule
{
    public Task<bool> ExistsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.ExistsAsync(memberKey, cancellationToken);

    public Task<MemberCardModel?> FindByPublicIdAsync(string publicId, CancellationToken cancellationToken = default) =>
        directory.FindByPublicIdAsync(publicId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        directory.ExistsByEmailAsync(email, cancellationToken);

    public Task<MemberSummaryModel?> FindAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.FindAsync(memberKey, cancellationToken);

    public Task<MemberSummaryModel?> FindByAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        directory.FindByAccountAsync(userKey, cancellationToken);

    public Task<Guid?> FindAccountKeyAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.FindAccountKeyAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<PlastLevel>> GetLevelsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.GetLevelsAsync(memberKey, cancellationToken);

    public Task<CurrentPlastLevelModel?> GetCurrentPlastLevelAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.GetCurrentPlastLevelAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        directory.GetWaitingLevelsAsync(memberKeys, cancellationToken);

    public Task<string?> GetPublicIdAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.GetPublicIdAsync(memberKey, cancellationToken);

    public Task<DateOnly?> GetDateOfBirthAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.GetDateOfBirthAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<ConfirmedAwardModel>> GetConfirmedAwardsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.GetConfirmedAwardsAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetByKeysAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        directory.GetByKeysAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<WarningModel>> GetActiveWarningsInKurinAsync(Guid kurinKey, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        directory.GetActiveWarningsInKurinAsync(kurinKey, nowUtc, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, MemberLookupDto>> GetLookupsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        directory.GetLookupsAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(IReadOnlyCollection<string> emails, IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> lastNames, CancellationToken cancellationToken = default) =>
        directory.FindPossibleMatchesAsync(emails, phoneNumbers, lastNames, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        directory.GetAllAsync(cancellationToken);

    public Task<Guid?> CreateImportedAsync(ImportedMemberModel person, CancellationToken cancellationToken = default) =>
        directory.CreateImportedAsync(person, cancellationToken);

    public Task<ServiceResult<MemberAccountInvitationModel>> InviteImportedAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        directory.InviteImportedAsync(memberKey, cancellationToken);
}
