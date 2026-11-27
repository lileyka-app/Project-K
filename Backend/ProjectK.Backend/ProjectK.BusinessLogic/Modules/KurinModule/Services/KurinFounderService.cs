using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.KurinModule.Requests;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// The kurin module's write door for an account activation that founds a kurin: take the founder
/// into the kurin their approval opened, and seat them as its Зв'язковий. Each call runs the kurin
/// module's own use case, so the rules of membership and offices stay where they are. The person
/// behind the account is opened earlier, by the <c>AccountActivated</c> event; this door only places
/// the person that event wrote.
/// <para>
/// A write contract on purpose: an event does not fit. Activation answers with a signed-in session,
/// and the kurin and roles in it are read from the membership and the office seated here, so both must be
/// written before the answer is built, not by a handler reacting after the save. The office is also
/// seated by the system, because the activating caller is still anonymous and nobody could authorize
/// the assignment.
/// </para>
/// <para>
/// Neither call reports a refusal back: activation goes on and signs the person in either way.
/// </para>
/// </summary>
internal interface IKurinFounderService
{
    /// <summary>
    /// Takes the person into the kurin they founded. Joining rather than placing: someone who
    /// already belongs to a kurin keeps it and founds the new one alongside.
    /// </summary>
    Task JoinFoundedKurinAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Seats the person as the kurin's Зв'язковий from today. The office sync grants the role.
    /// </summary>
    Task SeatFounderAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class KurinFounderService : IKurinFounderService
{
    private readonly ISender _sender;

    public KurinFounderService(ISender sender)
    {
        _sender = sender;
    }

    public async Task JoinFoundedKurinAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default)
    {
        await _sender.Send(new JoinKurinCommand(memberKey, kurinKey, GroupKey: null), cancellationToken);
    }

    public async Task SeatFounderAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default)
    {
        await _sender.Send(new UpsertLeadershipCommand(new UpsertLeadershipRequest
        {
            Type = LeadershipType.KV.ToString(),
            EntityKey = kurinKey,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            LeadershipHistories = new[]
            {
                new OfficeMemberDto
                {
                    Role = OfficeRole.Zvyazkovyi.ToString(),
                    StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                    Member = new MemberLookupDto { MemberKey = memberKey }
                }
            }
        })
        {
            // The activating user is still anonymous here, so there is no assigner to check.
            SeatedBySystem = true
        }, cancellationToken);
    }
}
