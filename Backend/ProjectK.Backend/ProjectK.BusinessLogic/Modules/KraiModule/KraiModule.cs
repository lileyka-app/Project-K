using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule;

/// <summary>
/// The door of the край: what a край allows, for every module that has to ask. Forwards to the
/// module's services.
/// </summary>
internal sealed class KraiModule : IKraiModule
{
    private readonly KraiProfileService _profiles;

    public KraiModule(KraiProfileService profiles)
    {
        _profiles = profiles;
    }

    public Task<KraiProfileDto?> GetForKraiAsync(string kraiCode, CancellationToken cancellationToken = default) =>
        _profiles.GetForKraiAsync(kraiCode, cancellationToken);

    public Task<KraiProfileDto?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _profiles.GetForKurinAsync(kurinKey, cancellationToken);
}
