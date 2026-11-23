using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.Common.Contracts.ScoreModule;

/// <summary>
/// The score module's door: what other modules and the host ask of точкування. It answers with
/// models from <c>Common/Models</c>, never an entity or a DTO.
/// </summary>
public interface IScoreModule
{
    /// <summary>
    /// Attendance sheets nobody filled in over the last two weeks, for someone who scores at least one
    /// гурток in the viewer's kurin; empty when точкування is off there or nothing is theirs to mark.
    /// </summary>
    Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default);

    /// <summary>Opens an empty kurin's score book, so the first dashboard request does not pay for compiling its queries.</summary>
    Task WarmUpAsync(CancellationToken cancellationToken = default);
}
