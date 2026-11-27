using MediatR;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>
/// Sets how long a kurin's done tasks stay on the board and its archive is kept. Gated as kurin settings.
/// The rules are stored on the kurin, so the kurin writes them; the agenda's endpoint sends this command.
/// </summary>
public sealed record SetAgendaArchivePolicyCommand(Guid KurinKey, int? AutoArchiveAfterDays, int? PurgeAfterDays)
    : IRequest<ServiceResult<AgendaArchivePolicyDto>>;

internal sealed class SetAgendaArchivePolicyCommandHandler : IRequestHandler<SetAgendaArchivePolicyCommand, ServiceResult<AgendaArchivePolicyDto>>
{
    /// <summary>What the kurin's journal calls this setting.</summary>
    public const string Label = "Архів задач";

    private readonly IUnitOfWork _uow;
    private readonly IJournalModule _audit;

    public SetAgendaArchivePolicyCommandHandler(IUnitOfWork uow, IJournalModule audit)
    {
        _uow = uow;
        _audit = audit;
    }

    public async Task<ServiceResult<AgendaArchivePolicyDto>> Handle(SetAgendaArchivePolicyCommand request, CancellationToken cancellationToken)
    {
        if (request.AutoArchiveAfterDays is < 1 or > 3650 || request.PurgeAfterDays is < 1 or > 3650)
        {
            return ServiceResult<AgendaArchivePolicyDto>.Failure(ResultType.BadRequest, KurinErrors.AgendaArchivePolicyRange, "A period is between 1 and 3650 days, or empty to switch it off.");
        }

        var kurin = await _uow.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<AgendaArchivePolicyDto>();
        }

        var changes = JournalChangeRules.Of(
            ("autoArchiveAfterDays", kurin.TaskAutoArchiveAfterDays, request.AutoArchiveAfterDays),
            ("purgeAfterDays", kurin.TaskArchivePurgeAfterDays, request.PurgeAfterDays));

        kurin.TaskAutoArchiveAfterDays = request.AutoArchiveAfterDays;
        kurin.TaskArchivePurgeAfterDays = request.PurgeAfterDays;
        if (changes.Count > 0)
        {
            await _audit.RecordAsync(
                new KurinJournalEntryModel(JournalArea.Settings, JournalActionRules.Settings.ArchivePolicyChanged, kurin.KurinKey, Label, Changes: changes, KurinKey: kurin.KurinKey),
                cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return new ServiceResult<AgendaArchivePolicyDto>(ResultType.Success,
            new AgendaArchivePolicyDto { AutoArchiveAfterDays = kurin.TaskAutoArchiveAfterDays, PurgeAfterDays = kurin.TaskArchivePurgeAfterDays });
    }
}
