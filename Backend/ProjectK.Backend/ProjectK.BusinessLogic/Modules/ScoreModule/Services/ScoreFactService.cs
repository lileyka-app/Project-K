using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ScoreModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Services;

/// <summary>
/// The facts other modules know that are worth points — a вмілість confirmed, a quarter of вкладка
/// paid, a пересторога in force. The ledger takes them as it takes marks; where they come from is
/// this seam's business.
/// </summary>
internal interface IScoreFactService
{
    Task<IReadOnlyList<ScoreFactModel>> ForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
/// <remarks>
/// Asks each module through its contract and turns what it says into facts about memberships: a
/// вмілість or a пересторога is a person's, so it is put on the membership the person held in this
/// kurin on that day, or their latest one here when the day falls outside every stay. Nothing is
/// kept — a пересторога revoked or a вмілість taken back is simply not here next time.
/// </remarks>
internal sealed class ScoreFactService : IScoreFactService
{
    private readonly IKurinModule _kurin;
    private readonly IProbesAndBadgesModule _progress;
    private readonly IMemberModule _members;
    private readonly IDuesModule _dues;
    private readonly TimeProvider _time;

    public ScoreFactService(
        IKurinModule memberships,
        IProbesAndBadgesModule progress,
        IMemberModule members,
        IDuesModule dues,
        TimeProvider time)
    {
        _kurin = memberships;
        _progress = progress;
        _members = members;
        _dues = dues;
        _time = time;
    }

    public async Task<IReadOnlyList<ScoreFactModel>> ForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var stays = (await _kurin.GetInKurinAsync(kurinKey, cancellationToken))
            .Where(m => m.Kind == MembershipKind.Youth)
            .ToLookup(m => m.MemberKey);

        var facts = new List<ScoreFactModel>();

        var progress = await _progress.GetFactsForKurinAsync(kurinKey, cancellationToken);
        foreach (var badge in progress.Badges)
        {
            Add(facts, stays, badge.MemberKey, ScoreOrigin.Skill, 0, badge.ConfirmedAtUtc);
        }

        foreach (var point in progress.ProbePoints)
        {
            Add(facts, stays, point.MemberKey, ScoreOrigin.ProbePoint, 0, point.SignedAtUtc);
        }

        foreach (var probe in progress.Probes)
        {
            Add(facts, stays, probe.MemberKey, ScoreOrigin.Probe, 0, probe.ClosedAtUtc);
        }

        foreach (var warning in await _members.GetActiveWarningsInKurinAsync(kurinKey, now, cancellationToken))
        {
            Add(facts, stays, warning.MemberKey, ScoreOrigin.Warning, (int)warning.Level, warning.IssuedAtUtc);
        }

        foreach (var quarter in await _dues.GetPaidQuartersAsync(kurinKey, cancellationToken))
        {
            facts.Add(new ScoreFactModel(quarter.MembershipKey, ScoreOrigin.Dues, 0, quarter.LastDay));
        }

        return facts;
    }

    private static void Add(List<ScoreFactModel> facts, ILookup<Guid, KurinMembershipModel> stays, Guid memberKey, ScoreOrigin source, int variant, DateTime onUtc)
    {
        var day = DateOnly.FromDateTime(onUtc);
        var membership = stays[memberKey]
            .FirstOrDefault(m => DateOnly.FromDateTime(m.JoinedAtUtc) <= day && (m.LeftAtUtc is null || DateOnly.FromDateTime(m.LeftAtUtc.Value) >= day))
            ?? stays[memberKey].OrderByDescending(m => m.JoinedAtUtc).FirstOrDefault();

        if (membership is not null)
        {
            facts.Add(new ScoreFactModel(membership.MembershipKey, source, variant, day));
        }
    }
}
