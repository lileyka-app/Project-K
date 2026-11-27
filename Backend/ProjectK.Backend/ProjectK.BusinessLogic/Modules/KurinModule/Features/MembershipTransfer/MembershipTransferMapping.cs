using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using KurinEntity = ProjectK.Common.Entities.KurinModule.Kurin;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>How a request between kurins names the kurins on either side.</summary>
internal static class MembershipTransferMapping
{
    /// <summary>The kurin as read, or one nobody can find any more: a key and no name.</summary>
    public static MembershipTransferKurinDto ToRequestKurinDto(this KurinEntity? kurin, Guid kurinKey)
        => new(kurinKey, kurin?.Number, kurin?.NamedAfter, kurin is null ? [] : KurinUladRules.NumberingOf(kurin));
}
