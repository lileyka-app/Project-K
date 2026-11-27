using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule;

/// <summary>The member module's door: forwards to its member service.</summary>
internal sealed class MemberModule : IMemberModule
{
    private readonly MemberService _members;

    public MemberModule(MemberService members)
    {
        _members = members;
    }

    public Task<bool> ExistsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.ExistsAsync(memberKey, cancellationToken);

    public Task<MemberCardModel?> FindByPublicIdAsync(string publicId, CancellationToken cancellationToken = default) =>
        _members.FindByPublicIdAsync(publicId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _members.ExistsByEmailAsync(email, cancellationToken);

    public Task<MemberModel?> FindAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.FindAsync(memberKey, cancellationToken);

    public Task<MemberModel?> FindByAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _members.FindByAccountAsync(userKey, cancellationToken);

    public Task<Guid?> FindAccountKeyAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.FindAccountKeyAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<PlastLevel>> GetLevelsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.GetLevelsAsync(memberKey, cancellationToken);

    public Task<CurrentPlastLevelModel?> GetCurrentPlastLevelAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.GetCurrentPlastLevelAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _members.GetWaitingLevelsAsync(memberKeys, cancellationToken);

    public Task<string?> GetPublicIdAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.GetPublicIdAsync(memberKey, cancellationToken);

    public Task<DateOnly?> GetDateOfBirthAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.GetDateOfBirthAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<ConfirmedAwardModel>> GetConfirmedAwardsAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.GetConfirmedAwardsAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberModel>> GetByKeysAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _members.GetByKeysAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<WarningModel>> GetActiveWarningsInKurinAsync(Guid kurinKey, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        _members.GetActiveWarningsInKurinAsync(kurinKey, nowUtc, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, MemberLookupDto>> GetLookupsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _members.GetLookupsAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(IReadOnlyCollection<string> emails, IReadOnlyCollection<string> phoneNumbers, IReadOnlyCollection<string> lastNames, CancellationToken cancellationToken = default) =>
        _members.FindPossibleMatchesAsync(emails, phoneNumbers, lastNames, cancellationToken);

    public Task<IReadOnlyCollection<MemberModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _members.GetAllAsync(cancellationToken);

    public Task<Guid?> CreateImportedAsync(ImportedMemberModel person, CancellationToken cancellationToken = default) =>
        _members.CreateImportedAsync(person, cancellationToken);

    public Task<ServiceResult<MemberAccountInvitationModel>> InviteImportedAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _members.InviteImportedAsync(memberKey, cancellationToken);
}
