using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Member;

/// <summary>
/// The person's own points this пластовий рік in every kurin where they are a youth in a гурток, with
/// the гурток's place. Read from the same book as the table, so the two never disagree.
/// </summary>
public sealed record GetMyScoreQuery : IRequest<ServiceResult<IReadOnlyList<MyScoreDto>>>;

internal sealed class GetMyScoreQueryHandler(
    ICurrentMember me,
    KurinScoreService books,
    ICurrentUserContext currentUser,
    IKurinModule kurins)
    : IRequestHandler<GetMyScoreQuery, ServiceResult<IReadOnlyList<MyScoreDto>>>
{
    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<IReadOnlyList<MyScoreDto>>> Handle(GetMyScoreQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return ScoreErrors.NoMember<IReadOnlyList<MyScoreDto>>();
        }

        var rows = new List<MyScoreDto>();
        foreach (var membership in me.Memberships.Where(m => m.Kind == MembershipKind.Youth && m.GroupKey.HasValue && me.HasYouthProgramIn(m)))
        {
            // Switched off, точкування keeps its records but shows nowhere.
            if (!await kurins.IsScoreEnabledAsync(membership.KurinKey, cancellationToken))
            {
                continue;
            }

            var book = await books.OpenAsync(membership.KurinKey, cancellationToken);
            if (book.ResolvePeriod(new ScorePeriodRequest()) is not { } resolved)
            {
                continue;
            }

            var groupKey = membership.GroupKey!.Value;
            var table = book.Ledger.Groups(resolved.Period, book.GroupNames.Keys);
            var place = table.ToList().FindIndex(t => t.GroupKey == groupKey);
            var mine = book.Ledger.Members(resolved.Period).FirstOrDefault(p => p.MembershipKey == membership.MembershipKey);

            rows.Add(new MyScoreDto
            {
                Kurin = MyKurinRefDto.Of(membership, currentUser.KurinKey),
                GroupKey = groupKey,
                GroupName = book.GroupName(groupKey),
                PeriodLabel = resolved.Dto.Label,
                Total = mine?.Total ?? 0,
                BySource = mine?.BySource ?? new Dictionary<ScoreSource, int>(),
                GroupPlace = place + 1,
                GroupCount = table.Count,
                GroupScore = place >= 0 ? table[place].Score : 0,
                Algorithm = book.Algorithm
            });
        }

        return new ServiceResult<IReadOnlyList<MyScoreDto>>(ResultType.Success, rows);
    }
}
