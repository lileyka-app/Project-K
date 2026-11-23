using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule;

/// <summary>
/// The door of точкування: forwards to the module's services and answers with models only.
/// </summary>
/// <remarks>
/// Also registered as an <see cref="IDutySource"/>: «Справи» still collect every source, until they
/// ask each module's door instead (ARCH phase 7).
/// </remarks>
internal sealed class ScoreModule : IScoreModule, IDutySource
{
    private readonly ScoreDutyService _duties;
    private readonly ScoreBookService _books;

    public ScoreModule(ScoreDutyService duties, ScoreBookService books)
    {
        _duties = duties;
        _books = books;
    }

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        _duties.GetDutiesAsync(viewer, cancellationToken);

    public Task WarmUpAsync(CancellationToken cancellationToken = default) =>
        _books.OpenAsync(Guid.Empty, cancellationToken);
}
