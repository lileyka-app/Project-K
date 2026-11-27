using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Member;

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
