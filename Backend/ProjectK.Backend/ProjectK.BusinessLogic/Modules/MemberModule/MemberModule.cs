using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule;

/// <summary>The member module's door: forwards to its directory and roster-import services.</summary>
internal sealed class MemberModule : IMemberModule
{
    private readonly MemberDirectoryService _directory;
    private readonly MemberImportService _imports;

    public MemberModule(MemberDirectoryService directory, MemberImportService imports)
    {
        _directory = directory;
        _imports = imports;
    }

    public Task<bool> ExistsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.ExistsAsync(memberKey, cancellationToken);

    public Task<MemberCardModel?> FindByPublicIdAsync(string publicId, CancellationToken cancellationToken = default) =>
        _directory.FindByPublicIdAsync(publicId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _directory.ExistsByEmailAsync(email, cancellationToken);

    public Task<MemberSummaryModel?> FindAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.FindAsync(memberKey, cancellationToken);

    public Task<MemberSummaryModel?> FindByAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _directory.FindByAccountAsync(userKey, cancellationToken);

    public Task<Guid?> FindAccountKeyAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.FindAccountKeyAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<PlastLevel>> GetLevelsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.GetLevelsAsync(memberKey, cancellationToken);

    public Task<CurrentPlastLevelModel?> GetCurrentPlastLevelAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.GetCurrentPlastLevelAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _directory.GetWaitingLevelsAsync(memberKeys, cancellationToken);

    public Task<string?> GetPublicIdAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.GetPublicIdAsync(memberKey, cancellationToken);

    public Task<DateOnly?> GetDateOfBirthAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.GetDateOfBirthAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<ConfirmedAwardModel>> GetConfirmedAwardsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _directory.GetConfirmedAwardsAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetByKeysAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _directory.GetByKeysAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<WarningModel>> GetActiveWarningsInKurinAsync(Guid kurinKey, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        _directory.GetActiveWarningsInKurinAsync(kurinKey, nowUtc, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, MemberLookupDto>> GetLookupsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _directory.GetLookupsAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(IReadOnlyCollection<string> emails, IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> lastNames, CancellationToken cancellationToken = default) =>
        _directory.FindPossibleMatchesAsync(emails, phoneNumbers, lastNames, cancellationToken);

    public Task<IReadOnlyCollection<MemberSummaryModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _directory.GetAllAsync(cancellationToken);

    public Task<Guid?> CreateImportedAsync(ImportedMemberModel person, CancellationToken cancellationToken = default) =>
        _imports.CreateImportedAsync(person, cancellationToken);

    public Task<ServiceResult<MemberAccountInvitationModel>> InviteImportedAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _imports.InviteImportedAsync(memberKey, cancellationToken);
}
