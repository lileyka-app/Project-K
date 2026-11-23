using System.Text.Json;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Services;

/// <summary>
/// Writes the trail a change to the score leaves: one event per change, with the row as it stands
/// afterwards. Every score handler calls it before saving, so the event commits with the change.
/// </summary>
internal sealed class ScoreTrailService
{
    private readonly IUnitOfWork _unitOfWork;

    public ScoreTrailService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <summary>Appends one event: <paramref name="row"/> is serialized as it stands now.</summary>
    public void Record(
        Guid kurinKey,
        string subject,
        Guid subjectKey,
        string action,
        object row,
        Guid? actorUserKey,
        DateTime nowUtc)
    {
        _unitOfWork.ScoreTrailEvents.Create(new ScoreTrailEvent
        {
            KurinKey = kurinKey,
            Subject = subject,
            SubjectKey = subjectKey,
            Action = action,
            ActorUserKey = actorUserKey,
            OccurredAtUtc = nowUtc,
            Snapshot = JsonSerializer.Serialize(row, row.GetType())
        });
    }
}
