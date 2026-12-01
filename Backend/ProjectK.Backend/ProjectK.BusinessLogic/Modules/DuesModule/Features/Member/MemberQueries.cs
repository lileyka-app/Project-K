using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Member;

public sealed record GetMemberDuesQuery(Guid MemberKey) : IRequest<ServiceResult<MemberDuesDto>>;

/// <summary>
/// A person's вкладка in the kurin the caller acts in. The person may hold several accounts here —
/// one per гурток they were charged in — and the card adds them up.
/// </summary>
internal sealed class GetMemberDuesQueryHandler : IRequestHandler<GetMemberDuesQuery, ServiceResult<MemberDuesDto>>
{
    private const int RecentEntries = 8;
    private readonly DuesReadService _reads;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly IMemberModule _members;
    private readonly IIdentityModule _identity;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly IKraiModule _krai;

    public GetMemberDuesQueryHandler(
        DuesReadService reads,
        IUnitOfWork unitOfWork,
        IKurinModule memberships,
        IMemberModule members,
        IIdentityModule resourceAccess,
        ICurrentUserContext currentUser,
        TimeProvider time,
        IKraiModule krai)
    {
        _reads = reads;
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _members = members;
        _identity = resourceAccess;
        _currentUser = currentUser;
        _time = time;
        _krai = krai;
    }

    public async Task<ServiceResult<MemberDuesDto>> Handle(GetMemberDuesQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey is not { } kurinKey)
        {
            return DuesErrors.Refused<MemberDuesDto>();
        }

        var krai = (await _krai.GetForKurinAsync(kurinKey, cancellationToken)).ToDuesKrai();
        var current = krai.QuarterOf(_time.GetUtcNow());
        var everywhere = await _kurin.GetForMemberAsync(request.MemberKey, cancellationToken);
        var elsewhere = await ElsewhereAsync(request.MemberKey, kurinKey, everywhere, cancellationToken);
        var memberships = everywhere
            .Where(m => m.KurinKey == kurinKey)
            .ToList();
        if (memberships.Count == 0)
        {
            return new ServiceResult<MemberDuesDto>(ResultType.Success, NoAccount(kurinKey, krai, current, elsewhere));
        }

        var ledger = await _reads.OpenAsync(kurinKey, cancellationToken);
        var entries = await _unitOfWork.DuesEntries.GetForKurinAsync(kurinKey, cancellationToken);
        var groupNames = (await _unitOfWork.Groups.GetAllAsync(kurinKey, cancellationToken))
            .ToDictionary(g => g.GroupKey, g => g.Name);

        var mine = memberships.Select(m => m.MembershipKey).ToHashSet();
        var accounts = ledger.Accounts().Where(a => mine.Contains(a.MembershipKey)).ToList();
        if (accounts.Count == 0)
        {
            return new ServiceResult<MemberDuesDto>(ResultType.Success, NoAccount(kurinKey, krai, current, elsewhere));
        }

        var standing = memberships.FirstOrDefault(m => m.IsCurrent);
        var currentGroup = standing?.GroupKey;
        // In a kurin without гуртки the person's account is in the kurin's own box.
        var inKurinBox = standing is not null && currentGroup is null
            && accounts.Any(a => a.MembershipKey == standing.MembershipKey && a.GroupKey is null);
        var rate = standing is not null && (currentGroup.HasValue || inKurinBox)
            ? ledger.AmountFor(standing.MembershipKey, currentGroup, current, ledger.RateTagOf(standing.MembershipKey, current))
            : null;

        var names = await _reads.NamesAsync(kurinKey, cancellationToken);
        var canOpenGroup = currentGroup is { } groupKey
            && (await _identity.CheckAccessAsync(ResourceType.GroupDues, ResourceAction.Read, groupKey, cancellationToken)).IsAllowed;

        return new ServiceResult<MemberDuesDto>(ResultType.Success, new MemberDuesDto
        {
            HasAccount = true,
            KurinKey = kurinKey,
            Currency = krai.Currency,
            NumberLocale = krai.NumberLocale,
            CurrentQuarter = current.ToDto(),
            Balance = accounts.Sum(a => a.Balance),
            OwedToLeave = accounts.SelectMany(a => a.Quarters).Where(q => q.Quarter < current && q.Balance < 0).Sum(q => -q.Balance),
            QuarterRate = rate?.ToDto(),
            IsConcessionNow = standing is not null && ledger.IsConcession(standing.MembershipKey, current),
            ConcessionNamesNow = standing is null ? [] : ledger.GrantsIn(standing.MembershipKey, current).Select(g => g.Name).ToList(),
            CurrentGroupKey = currentGroup,
            CurrentGroupName = currentGroup is { } ck ? groupNames.GetValueOrDefault(ck) : null,
            CanOpenGroupDues = canOpenGroup,
            Accounts = accounts
                .Select(a => new MemberDuesAccountDto
                {
                    GroupKey = a.GroupKey,
                    GroupName = a.GroupKey is { } ak ? groupNames.GetValueOrDefault(ak, "—") : DuesNamesModel.KurinBox,
                    Standing = DuesAccountStandingRules.Of(hasLeft: standing is null, standsInThisGroup: a.GroupKey == currentGroup),
                    Quarters = a.Quarters.Select(q => new DuesAccountQuarterDto
                    {
                        Quarter = q.Quarter.ToDto(),
                        Charged = q.Charged.ToDto(),
                        Paid = q.Paid.ToDto(),
                        Balance = q.Balance,
                        IsConcession = q.IsConcession,
                        ConcessionName = null
                    }).ToList(),
                    Charged = a.Charged,
                    Payments = a.Payments,
                    Balance = a.Balance
                })
                .OrderBy(a => a.Standing)
                .ToList(),
            Entries = entries
                .Where(e => e.MembershipKey is { } mk && mine.Contains(mk))
                .OrderByDescending(e => e.OccurredOn)
                .ThenByDescending(e => e.CreatedDate)
                .Take(RecentEntries)
                .Select(names.ToDto)
                .ToList(),
            Elsewhere = elsewhere
        });
    }

    /// <summary>
    /// The person's balance in each of their other current kurins, read only for the person themself.
    /// Each kurin counts in its own край's currency.
    /// </summary>
    private async Task<IReadOnlyList<MemberDuesElsewhereDto>> ElsewhereAsync(
        Guid memberKey,
        Guid kurinKey,
        IReadOnlyCollection<MembershipDto> everywhere,
        CancellationToken cancellationToken)
    {
        var others = everywhere.Where(m => m.IsCurrent && m.KurinKey != kurinKey).ToList();
        if (others.Count == 0
            || _currentUser.UserId is not { } caller
            || await _members.FindAccountKeyAsync(memberKey, cancellationToken) != caller)
        {
            return [];
        }

        var levels = await _members.GetLevelsAsync(memberKey, cancellationToken);
        var result = new List<MemberDuesElsewhereDto>();
        foreach (var kurin in others.GroupBy(m => m.KurinKey))
        {
            var ledger = await _reads.OpenAsync(kurin.Key, cancellationToken);
            // Every stretch in that kurin, closed ones too: a debt from before a move is still owed there.
            var mine = everywhere.Where(m => m.KurinKey == kurin.Key).Select(m => m.MembershipKey).ToHashSet();
            var accounts = ledger.Accounts().Where(a => mine.Contains(a.MembershipKey)).ToList();
            if (accounts.Count == 0)
            {
                continue;
            }

            var krai = (await _krai.GetForKurinAsync(kurin.Key, cancellationToken)).ToDuesKrai();
            var line = kurin.First().InLineOf(levels);
            result.Add(new MemberDuesElsewhereDto
            {
                KurinKey = kurin.Key,
                KurinNumber = line.KurinNumber,
                KurinNamedAfter = line.KurinNamedAfter,
                Branch = line.Branch,
                Numbering = line.Numbering,
                Currency = krai.Currency,
                NumberLocale = krai.NumberLocale,
                Balance = accounts.Sum(a => a.Balance)
            });
        }

        return result;
    }

    /// <summary>
    /// The card of someone never charged here, counted in the kurin's край all the same: the zero
    /// it shows is in the money the kurin would charge them in.
    /// </summary>
    private static MemberDuesDto NoAccount(Guid kurinKey, DuesKraiModel krai, DuesQuarterModel current, IReadOnlyList<MemberDuesElsewhereDto> elsewhere) => new()
    {
        HasAccount = false,
        KurinKey = kurinKey,
        Currency = krai.Currency,
        NumberLocale = krai.NumberLocale,
        CurrentQuarter = current.ToDto(),
        Balance = 0,
        OwedToLeave = 0,
        QuarterRate = null,
        IsConcessionNow = false,
        ConcessionNamesNow = [],
        CurrentGroupKey = null,
        CurrentGroupName = null,
        CanOpenGroupDues = false,
        Accounts = [],
        Entries = [],
        Elsewhere = elsewhere
    };
}

/// <summary>
/// The person's вкладка in every kurin that has ever charged them. A kurin with no account for them —
/// no rates, or a membership that is never charged — is not a row: there is nothing to owe there.
/// </summary>
public sealed record GetMyDuesQuery : IRequest<ServiceResult<IReadOnlyList<MyDuesDto>>>;

internal sealed class GetMyDuesQueryHandler : IRequestHandler<GetMyDuesQuery, ServiceResult<IReadOnlyList<MyDuesDto>>>
{
    private readonly ICurrentMember _me;
    private readonly DuesReadService _reads;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly IKraiModule _krai;

    public GetMyDuesQueryHandler(ICurrentMember me, DuesReadService reads, ICurrentUserContext currentUser, TimeProvider time, IKraiModule krai)
    {
        _me = me;
        _reads = reads;
        _currentUser = currentUser;
        _time = time;
        _krai = krai;
    }

    public async Task<ServiceResult<IReadOnlyList<MyDuesDto>>> Handle(GetMyDuesQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return DuesErrors.NoMember<IReadOnlyList<MyDuesDto>>();
        }

        var rows = new List<MyDuesDto>();

        foreach (var membership in me.Memberships)
        {
            var krai = (await _krai.GetForKurinAsync(membership.KurinKey, cancellationToken)).ToDuesKrai();
            var quarter = krai.QuarterOf(_time.GetUtcNow());
            var ledger = await _reads.OpenAsync(membership.KurinKey, cancellationToken);
            var accounts = ledger.Accounts().Where(a => a.MembershipKey == membership.MembershipKey).ToList();
            if (accounts.Count == 0)
            {
                continue;
            }

            // In a kurin without гуртки the person's account is in the kurin's own box, priced by their tags.
            var inKurinBox = membership.GroupKey is null && accounts.Any(a => a.GroupKey is null);
            var rate = membership.GroupKey.HasValue || inKurinBox
                ? ledger.AmountFor(membership.MembershipKey, membership.GroupKey, quarter, ledger.RateTagOf(membership.MembershipKey, quarter)).Total
                : (decimal?)null;

            rows.Add(new MyDuesDto
            {
                Kurin = MyKurinRefDto.Of(membership, _currentUser.KurinKey),
                GroupName = membership.GroupName,
                Currency = krai.Currency,
                NumberLocale = krai.NumberLocale,
                QuarterYear = quarter.Year,
                QuarterNumber = quarter.Number,
                Balance = accounts.Sum(a => a.Balance),
                QuarterRate = rate,
                IsConcession = ledger.IsConcession(membership.MembershipKey, quarter),
                ConcessionNames = ledger.GrantsIn(membership.MembershipKey, quarter).Select(g => g.Name).ToList()
            });
        }

        return new ServiceResult<IReadOnlyList<MyDuesDto>>(ResultType.Success, rows);
    }
}
