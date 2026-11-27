using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

internal sealed class MembershipTransferOptionsService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;

    public MembershipTransferOptionsService(IUnitOfWork unitOfWork, IMemberModule members)
    {
        _unitOfWork = unitOfWork;
        _members = members;
    }

    /// <summary>The route as the asking kurin's screen reads it, with the kurins to choose from named.</summary>
    public async Task<MembershipTransferOptionsDto> GetOptionsAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken)
    {
        var route = await ResolveAsync(memberKey, toKurinKey, cancellationToken);
        var kurins = new List<MembershipTransferKurinDto>(route.AskableKurinKeys.Count);
        foreach (var kurinKey in route.AskableKurinKeys)
        {
            kurins.Add((await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken)).ToRequestKurinDto(kurinKey));
        }

        return new MembershipTransferOptionsDto(route.ToSenior, route.JoinsAtOnce, route.PersonAnswers, route.TransferAllowed, kurins, route.StillYouth, route.AlongsideAllowed);
    }

    public async Task<MembershipTransferOptionsModel> ResolveAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken)
    {
        var memberUserKey = (await _members.FindAsync(memberKey, cancellationToken))?.UserKey;
        var toKurin = await _unitOfWork.Kurins.GetByKeyAsync(toKurinKey, cancellationToken);
        var toSenior = toKurin is not null && KurinUladSetRules.IsSenior(toKurin.Branch);

        var open = (await _unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken))
            .Where(m => m.LeftAtUtc is null && m.KurinKey != toKurinKey)
            .ToList();

        var route = Route(toSenior, memberUserKey.HasValue, open) with
        {
            AlongsideAllowed = toKurin is null || !SeniorMembershipRules.WouldStandInTwo(toKurin.Branch, open.Select(m => m.Branch))
        };
        if (!toSenior)
        {
            return route;
        }

        // Someone still in УПЮ is not a senior kurin's to ask: the counting ступені and the kurins they
        // stand in decide, as on their card. Moving up from УПЮ is a step of its own.
        // Someone who stands nowhere has no Звʼязковий to confirm the senior ступінь they entered for
        // themselves, so here it counts: otherwise no senior kurin could ever ask for them.
        var levels = (await _members.GetLevelsAsync(memberKey, cancellationToken)).ToList();
        if (open.Count == 0)
        {
            levels.AddRange((await _members.GetWaitingLevelsAsync([memberKey], cancellationToken)).Select(waiting => waiting.PlastLevel));
        }

        return route with { StillYouth = UladRules.Of(levels, open.Select(m => m.Branch)) == Ulad.UPYu };
    }

    private static MembershipTransferOptionsModel Route(bool toSenior, bool hasAccount, List<MembershipDto> open)
    {
        if (open.Count == 0)
        {
            // Someone who has left every kurin decides for themselves where they go next as a senior;
            // a youth kurin takes them in at once, as before.
            return toSenior && hasAccount
                ? new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: true, TransferAllowed: false, [])
                : new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: true, PersonAnswers: false, TransferAllowed: false, []);
        }

        var sameLine = open.Where(m => KurinUladSetRules.IsSenior(m.Branch) == toSenior).Select(m => m.KurinKey).Distinct().ToList();
        if (sameLine.Count > 0)
        {
            return new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: true, sameLine);
        }

        var youthIn = open
            .Where(m => !KurinUladSetRules.IsSenior(m.Branch) && m.Kind == MembershipKind.Youth)
            .Select(m => m.KurinKey).Distinct().ToList();
        if (toSenior && youthIn.Count > 0)
        {
            return new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: false, youthIn);
        }

        return hasAccount
            ? new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: true, TransferAllowed: false, [])
            // Without an account there is nobody to answer but the kurin they stand in.
            : new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: false,
                open.Select(m => m.KurinKey).Distinct().ToList());
    }
}
