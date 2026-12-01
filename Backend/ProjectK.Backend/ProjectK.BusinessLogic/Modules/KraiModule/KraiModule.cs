using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule;

/// <summary>
/// The door of the край: what a край allows, for every module that has to ask. Forwards to the
/// module's services.
/// </summary>
internal sealed class KraiModule(KraiProfileService profiles) : IKraiModule
{
    public Task<KraiProfileDto?> GetForKraiAsync(string kraiCode, CancellationToken cancellationToken = default) =>
        profiles.GetForKraiAsync(kraiCode, cancellationToken);

    public Task<KraiProfileDto?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        profiles.GetForKurinAsync(kurinKey, cancellationToken);
}
