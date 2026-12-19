using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// A person's <see cref="ProbeSequenceRules"/>, read from their progress, their гурток's edition and the
/// catalogue. The one place clients, the dashboard and the guards on signing take it from.
/// </summary>
internal interface IMemberProbeSequenceService
{
    /// <summary>Empty when the member does not exist.</summary>
    Task<IReadOnlyList<ProbeSummaryDto>> ForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Why the person may not start this probe now — another edition's, or the one before it still open —
    /// or null when they may. Asked only for a probe not started yet: one already under way may go on.
    /// </summary>
    Task<ServiceResult.Failure?> RefuseStartAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);
}

internal sealed class MemberProbeSequenceService(
    IUnitOfWork unitOfWork,
    IProbeCatalogService probeCatalogService,
    IKurinModule memberships)
    : IMemberProbeSequenceService
{
    private readonly IProbeCatalogService _catalog = probeCatalogService;

    public async Task<IReadOnlyList<ProbeSummaryDto>> ForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        return (await ReadAsync(memberKey, cancellationToken))?.Line ?? [];
    }

    public async Task<ServiceResult.Failure?> RefuseStartAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        if (await ReadAsync(memberKey, cancellationToken) is not { } read)
        {
            return ProbeSequenceRules.NotInSequence;
        }

        var place = read.Line.ToList().FindIndex(probe => probe.Id == probeId);
        if (place < 0)
        {
            return ProbeSequenceRules.NotInSequence;
        }

        if (place == 0)
        {
            return null;
        }

        return read.Progress.TryGetValue(read.Line[place - 1].Id, out var previous) && ProbeSequenceRules.IsClosed(previous)
            ? null
            : ProbeSequenceRules.WaitsForPrevious;
    }

    public async Task<IReadOnlyDictionary<Guid, MemberProbeEditionModel>> GetMemberProbeEditionsAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default)
    {
        if (memberKeys.Count == 0)
        {
            return new Dictionary<Guid, MemberProbeEditionModel>();
        }

        var catalog = _catalog.GetProbeSummaries();
        var rows = await unitOfWork.ProbeProgresses.GetByMemberKeysAsync(memberKeys, cancellationToken);

        var standings = new Dictionary<Guid, MemberProbeEditionModel>();
        foreach (var person in rows.GroupBy(row => row.MemberKey))
        {
            var statuses = Statuses(person);
            if (ProbeSequenceRules.BoundBy(catalog, statuses) is { } held)
            {
                standings[person.Key] = new MemberProbeEditionModel(person.Key, held.Edition, held.Title, IsBound: true);
                continue;
            }

            var underWay = catalog
                .Where(probe => statuses.TryGetValue(probe.Id, out var status) && status == ProbeProgressStatus.InProgress)
                .OrderByDescending(probe => probe.Order)
                .FirstOrDefault();
            if (underWay is not null)
            {
                standings[person.Key] = new MemberProbeEditionModel(person.Key, underWay.Edition, underWay.Title, IsBound: false);
            }
        }

        return standings;
    }

    private async Task<(IReadOnlyList<ProbeSummaryDto> Line, IReadOnlyDictionary<string, ProbeProgressStatus> Progress)?> ReadAsync(
        Guid memberKey,
        CancellationToken cancellationToken)
    {
        if ((await memberships.FindInYouthKurinAsync(memberKey, cancellationToken))?.KurinKey is not { } kurinKey)
        {
            return null;
        }

        var progress = Statuses(await unitOfWork.ProbeProgresses.GetByMemberKeyAsync(memberKey, cancellationToken));
        var groupEdition = await memberships.ForMemberAsync(memberKey, kurinKey, cancellationToken);

        return (ProbeSequenceRules.Of(_catalog.GetProbeSummaries(), progress, groupEdition), progress);
    }

    // One row per probe is the rule; should a duplicate slip in, the furthest status counts.
    private static Dictionary<string, ProbeProgressStatus> Statuses(IEnumerable<ProbeProgress> rows) =>
        rows.GroupBy(row => row.ProbeId, StringComparer.Ordinal)
            .ToDictionary(probe => probe.Key, probe => probe.Max(row => row.Status), StringComparer.Ordinal);
}
