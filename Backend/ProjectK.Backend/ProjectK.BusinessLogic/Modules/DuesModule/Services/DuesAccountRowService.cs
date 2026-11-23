using ProjectK.BusinessLogic.Modules.DuesModule.Features;
using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Models.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>
/// The treasurer's register in one shape for every box: a гурток's accounts and a senior kurin's own.
/// Each row carries the person's quarters, пільги, what the running quarter costs them, and the tags
/// the viewer may see on them, so one screen component filters and exports both.
/// </summary>
internal sealed class DuesAccountRowService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinTagVisibility _tagVisibility;
    private readonly IDuesKurinShapeService _shape;

    public DuesAccountRowService(IUnitOfWork unitOfWork, IKurinTagVisibility tagVisibility, IDuesKurinShapeService shape)
    {
        _unitOfWork = unitOfWork;
        _tagVisibility = tagVisibility;
        _shape = shape;
    }

    /// <summary>The kurin's tags and who carries them, cut to what the viewer may see; none with tags off.</summary>
    public async Task<DuesTagLensModel> TagsAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        if (!await _shape.TagsOnAsync(kurinKey, cancellationToken))
        {
            return new DuesTagLensModel([], new Dictionary<Guid, IReadOnlyCollection<Guid>>(), (_, _) => false);
        }

        var shows = await _tagVisibility.ShowsTagsOfAsync(kurinKey, cancellationToken);
        var tags = (await _unitOfWork.KurinTags.GetForKurinAsync(kurinKey, cancellationToken))
            .Select(t => new DuesTagDto { TagKey = t.KurinTagKey, Name = t.Name, ColorHex = t.ColorHex })
            .ToList();
        var byMember = tags.Count == 0
            ? new Dictionary<Guid, IReadOnlyCollection<Guid>>()
            : await _shape.TagsByMemberAsync(kurinKey, cancellationToken);
        return new DuesTagLensModel(tags, byMember, shows);
    }

    /// <summary>
    /// The rows of one box: <paramref name="groupKey"/> for a гурток, null for the kurin's own. A
    /// membership the kurin no longer has is a removed person, not someone who left: their rows were
    /// closed on removal, and older leftovers must not show as a nameless line.
    /// </summary>
    public static IReadOnlyList<DuesAccountDto> Map(
        IEnumerable<DuesAccountModel> accounts,
        Guid? groupKey,
        DuesLedgerModel ledger,
        DuesNamesModel names,
        IReadOnlyList<DuesConcessionGrant> grants,
        DuesQuarterModel current,
        DuesTagLensModel tags)
    {
        return accounts
            .Where(a => a.GroupKey == groupKey && names.Memberships.ContainsKey(a.MembershipKey))
            .Select(a =>
            {
                var membership = names.Memberships[a.MembershipKey];
                var standing = DuesAccountStandingRules.Of(
                    hasLeft: membership.LeftAtUtc.HasValue,
                    standsInThisGroup: membership.GroupKey == groupKey);
                var rateTag = ledger.RateTagOf(a.MembershipKey, current);
                var accountKey = names.AccountOf(membership.MemberKey);
                return new DuesAccountDto
                {
                    MembershipKey = a.MembershipKey,
                    MemberKey = membership.MemberKey,
                    FullName = names.OfMembership(a.MembershipKey),
                    Standing = standing,
                    IsConcessionNow = ledger.IsConcession(a.MembershipKey, current),
                    TagKeys = tags.Of(membership.MemberKey, accountKey, membership.GroupKey),
                    RateNow = standing == DuesAccountStanding.Current
                        ? ledger.AmountFor(a.MembershipKey, groupKey, current, rateTag).Total
                        : null,
                    // The tag a quarter is priced by names a tag on the person: hidden where their tags are.
                    RateTagKey = groupKey is null && tags.Shows(accountKey, membership.GroupKey) ? rateTag : null,
                    Grants = grants
                        .Where(g => g.MembershipKey == a.MembershipKey)
                        .OrderByDescending(g => g.FromQuarter)
                        .Select(g => g.ToDto(current))
                        .ToList(),
                    Quarters = a.Quarters.Select(q => new DuesAccountQuarterDto
                    {
                        Quarter = q.Quarter.ToDto(),
                        Charged = q.Charged.ToDto(),
                        Paid = q.Paid.ToDto(),
                        Balance = q.Balance,
                        IsConcession = q.IsConcession,
                        ConcessionName = q.ConcessionName
                    }).ToList(),
                    Charged = a.Charged,
                    Payments = a.Payments,
                    Balance = a.Balance
                };
            })
            .OrderBy(a => a.Standing)
            .ThenBy(a => a.FullName)
            .ToList();
    }
}
