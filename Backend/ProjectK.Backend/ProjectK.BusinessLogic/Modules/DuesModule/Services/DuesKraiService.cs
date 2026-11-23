using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Contracts.KraiModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>What the край a kurin belongs to says about money: currency, number format, zone and its dues.</summary>
internal sealed class DuesKraiService
{
    private readonly IKraiModule _krai;

    public DuesKraiService(IKraiModule krai)
    {
        _krai = krai;
    }

    /// <summary>The kurin's край as dues read it; the default when the kurin has no profile.</summary>
    public async Task<DuesKraiModel> ForKurinAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var profile = await _krai.GetForKurinAsync(kurinKey, cancellationToken);
        return profile is null ? DuesKraiModel.Default : profile.ToDuesKrai();
    }
}
