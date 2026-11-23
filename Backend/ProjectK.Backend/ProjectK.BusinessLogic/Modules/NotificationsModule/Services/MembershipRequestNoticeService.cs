using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Services;

/// <summary>
/// Who hears about a request between kurins. It goes to the Звʼязковий of a kurin and nobody else in
/// its провід: only that office answers or sends requests, and a kurin always has one.
/// </summary>
internal sealed class MembershipRequestNoticeService
{
    private readonly IUnitOfWork _unitOfWork;

    public MembershipRequestNoticeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <summary>The accounts of the kurin's Звʼязкові.</summary>
    public async Task<IReadOnlyCollection<Guid>> ZvyazkoviAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var office = new MemberOfficeModel(LeadershipType.KV, LeadershipRole.Zvyazkovyi);
        return (await _unitOfWork.Leaderships.GetOfficeHoldersAsync(kurinKey, LeadershipType.KV, cancellationToken))
            .Where(holder => holder.UserKey.HasValue && holder.Office == office)
            .Select(holder => holder.UserKey!.Value)
            .Distinct()
            .ToList();
    }

    /// <summary>The kurin as a notice names it.</summary>
    public async Task<string> KurinAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
        return kurin is null ? "інший курінь" : KurinBranchRules.InText(kurin);
    }
}
