using ProjectK.Common.Dtos.KraiModule;

namespace ProjectK.Common.Contracts.KraiModule;

/// <summary>
/// The one place code asks what a край allows. Nothing outside it reads the profile tables or
/// checks a край code to decide behaviour.
/// </summary>
public interface IKraiProfileDirectory
{
    /// <summary>The profile of a край; null when the instance has no such край.</summary>
    Task<KraiProfileDto?> GetForKraiAsync(string kraiCode, CancellationToken cancellationToken = default);

    /// <summary>The profile a kurin works under; null when the kurin is not there.</summary>
    Task<KraiProfileDto?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}
