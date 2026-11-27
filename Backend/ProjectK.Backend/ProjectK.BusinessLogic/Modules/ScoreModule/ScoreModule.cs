using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule;

/// <summary>
/// The door of точкування: forwards to the module's services and answers with models only.
/// </summary>
internal sealed class ScoreModule : IScoreModule
{
    private readonly ScoreDutyService _duties;
    private readonly KurinScoreService _books;

    public ScoreModule(ScoreDutyService duties, KurinScoreService books)
    {
        _duties = duties;
        _books = books;
    }

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        _duties.GetDutiesAsync(viewer, cancellationToken);

    public Task WarmUpAsync(CancellationToken cancellationToken = default) =>
        _books.OpenAsync(Guid.Empty, cancellationToken);
}
