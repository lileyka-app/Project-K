using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>Reads the names a kurin's dues are shown with, in one read each.</summary>
internal sealed class DuesNameService
{
    private readonly IMembershipDirectory _memberships;
    private readonly IMemberDirectory _members;

    public DuesNameService(IMembershipDirectory memberships, IMemberDirectory members)
    {
        _memberships = memberships;
        _members = members;
    }

    public async Task<DuesNamesModel> LoadAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var inKurin = (await _memberships.GetInKurinAsync(kurinKey, cancellationToken)).ToDictionary(m => m.MembershipKey);
        var people = (await _memberships.GetPeopleInKurinAsync(kurinKey, cancellationToken)).Select(p => p.Person).ToList();

        // The kurin's people are those who stand in it now, but its dues still hold everyone who left
        // or moved on with a debt; read those by key, or their rows in «вибулі з боргом» say «—».
        var current = people.Select(p => p.MemberKey).ToHashSet();
        var leftKeys = inKurin.Values.Select(m => m.MemberKey).Where(key => !current.Contains(key)).Distinct().ToList();
        var left = leftKeys.Count == 0
            ? []
            : await _members.GetByKeysAsync(leftKeys, cancellationToken) ?? [];
        var named = people.Concat(left).ToList();

        return new DuesNamesModel(
            inKurin,
            MemberSummaryRules.ByMember(named),
            MemberSummaryRules.ByAccount(named),
            named.Where(p => p.UserKey.HasValue).GroupBy(p => p.MemberKey).ToDictionary(g => g.Key, g => g.First().UserKey!.Value),
            people.OrderBy(p => p.FullName).Select(p => new DuesPersonDto { MemberKey = p.MemberKey, FullName = p.FullName }).ToList());
    }
}
