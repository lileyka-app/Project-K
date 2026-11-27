using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Common.Contracts.ScoreModule;

public interface IKvBookCriterionRepository : IBaseEntityRepository<KvBookCriterion>
{
    /// <summary>The КВ's list, archived ones too, untracked.</summary>
    Task<IReadOnlyList<KvBookCriterion>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}
