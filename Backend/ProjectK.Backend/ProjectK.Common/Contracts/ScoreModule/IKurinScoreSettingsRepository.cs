using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Common.Contracts.ScoreModule;

public interface IKurinScoreSettingsRepository : IBaseEntityRepository<KurinScoreSetup>
{
    /// <summary>The kurin's settings, tracked — or null while it still scores the default way.</summary>
    Task<KurinScoreSetup?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}
