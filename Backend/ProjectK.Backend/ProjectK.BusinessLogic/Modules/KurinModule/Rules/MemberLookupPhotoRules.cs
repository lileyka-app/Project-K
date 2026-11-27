using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Rules;

/// <summary>
/// Turns the blob names the lookup projections carry into signed links. Without it the КВ and the
/// mentor pickers showed initials for people whose photo the member list already showed.
/// </summary>
internal static class MemberLookupPhotoRules
{
    public static TList WithPhotoLinks<TList>(this TList lookups, IBlobReadLinkService links)
        where TList : IEnumerable<MemberLookupDto>
    {
        foreach (var lookup in lookups)
        {
            lookup.ProfilePhotoUrl = links.For(lookup.ProfilePhotoBlobName);
        }

        return lookups;
    }
}
