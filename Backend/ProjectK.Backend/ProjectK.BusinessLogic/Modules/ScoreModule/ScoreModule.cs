using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule;

/// <summary>
/// The door of точкування: forwards to the module's services and answers with models only.
/// </summary>
internal sealed class ScoreModule(ScoreDutyService duties, KurinScoreService books) : IScoreModule
{
    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        duties.GetDutiesAsync(viewer, cancellationToken);

    public Task WarmUpAsync(CancellationToken cancellationToken = default) =>
        books.OpenAsync(Guid.Empty, cancellationToken);
}
