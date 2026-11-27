using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// What the kurin module will tell others about who holds which office: the проводи of a kurin, who
/// sits in them, and what a person or an account holds. Offices are answered for one kurin at a time,
/// which is what keeps a виховник's rights from following them into another.
/// <para>
/// The access layer asks by account and is answered by the account's own key, never by the person
/// behind it: that read goes through memberships and offices and never touches the member table. The
/// reads that name a person do so by member key, and hand back keys rather than people.
/// </para>
/// </summary>
internal interface IOfficeService
{
    /// <summary>
    /// The offices this account currently holds inside one kurin. An office of another kurin, or one
    /// held under a membership that has since ended, is not among them. Running a гурток of the
    /// kurin as виховник counts as the КВ's Виховник (<c>MentorOfficeRules</c>).
    /// </summary>
    Task<IReadOnlyCollection<OfficeModel>> GetForAccountInKurinAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every office a person has held, in any kurin, current and ended, as their card shows it: the
    /// role, its провід's type, the гурток it was held in and that гурток's kurin.
    /// </summary>
    Task<IReadOnlyList<OfficeDto>> GetHeldByMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default);

    /// <summary>The проводи and the КВ a person currently sits in, by their keys.</summary>
    Task<IReadOnlyList<Guid>> GetLeadershipKeysForMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default);

    /// <summary>Every провід and КВ of a kurin: the курінний and the КВ by the kurin, a гуртковий by its гурток.</summary>
    Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipsInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The member keys of those who currently hold an office in each of these проводи, in one call; a
    /// провід nobody holds now answers with an empty list.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHolderMemberKeysAsync(
        IReadOnlyCollection<Guid> leadershipKeys,
        CancellationToken cancellationToken = default);

    /// <summary>The accounts of those who currently hold an office in this провід.</summary>
    Task<IReadOnlyList<Guid>> GetHolderAccountKeysAsync(
        Guid leadershipKey,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class OfficeService : IOfficeService
{
    private readonly IUnitOfWork _unitOfWork;

    public OfficeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<OfficeDto>> GetHeldByMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default)
    {
        var histories = await _unitOfWork.Leaderships.GetHistoriesForMemberAsync(memberKey, cancellationToken);
        // Dissolved гуртки too: a person's history still names the гурток they led.
        var groups = (await _unitOfWork.Groups.GetByKeysIncludingDissolvedAsync(
                histories.Select(history => history.Leadership?.GroupKey).OfType<Guid>().Distinct().ToArray(),
                cancellationToken))
            .ToDictionary(group => group.GroupKey);
        return histories.Select(history => ToCardDto(history, groups)).ToList();
    }

    /// <summary>An office the person held, named by its провід: the type, the гурток and the kurin it is in.</summary>
    private static OfficeDto ToCardDto(Office history, IReadOnlyDictionary<Guid, Group> groups)
    {
        var group = history.Leadership?.GroupKey is { } groupKey ? groups.GetValueOrDefault(groupKey) : null;
        return new OfficeDto
        {
            LeadershipHistoryKey = history.LeadershipHistoryKey,
            MemberKey = history.MemberKey,
            LeadershipKey = history.LeadershipKey,
            Role = history.Role,
            LeadershipType = history.Leadership?.Type,
            GroupName = group?.Name,
            KurinKey = history.Leadership?.KurinKey ?? group?.KurinKey,
            StartDate = history.StartDate,
            EndDate = history.EndDate
        };
    }

    public async Task<IReadOnlyCollection<OfficeModel>> GetForAccountInKurinAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => MentorOfficeRules.WithAssignment(
            await _unitOfWork.Leaderships.GetActiveOfficesForAccountInKurinAsync(userKey, kurinKey, cancellationToken),
            await _unitOfWork.MentorAssignments.HasActiveInKurinAsync(userKey, kurinKey, cancellationToken));

    public Task<IReadOnlyList<Guid>> GetLeadershipKeysForMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Leaderships.GetActiveLeadershipKeysForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipsInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Leaderships.GetLeadershipRefsForKurinAsync(kurinKey, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHolderMemberKeysAsync(
        IReadOnlyCollection<Guid> leadershipKeys,
        CancellationToken cancellationToken = default)
    {
        var holders = new Dictionary<Guid, IReadOnlyList<Guid>>();
        foreach (var leadershipKey in leadershipKeys.Distinct())
        {
            holders[leadershipKey] = await _unitOfWork.Leaderships.GetActiveMemberKeysForLeadershipAsync(leadershipKey, cancellationToken);
        }

        return holders;
    }

    public Task<IReadOnlyList<Guid>> GetHolderAccountKeysAsync(
        Guid leadershipKey,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Leaderships.GetActiveMemberUserKeysForLeadershipAsync(leadershipKey, cancellationToken);
}
