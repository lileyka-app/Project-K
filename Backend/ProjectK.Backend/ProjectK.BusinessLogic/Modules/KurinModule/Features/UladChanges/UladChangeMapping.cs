using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using KurinEntity = ProjectK.Common.Entities.KurinModule.Kurin;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.UladChanges;

/// <summary>A kurin's request to change its гілки, as the kurin and the administrator read it.</summary>
internal static class UladChangeMapping
{
    public static UladChangeDto ToDto(this UladChange request, KurinEntity kurin, string? requestedByName) => new(
        KurinBranchRequestKey: request.UladChangeKey,
        KurinKey: kurin.KurinKey,
        KraiCode: kurin.KraiCode,
        KurinNamedAfter: kurin.NamedAfter,
        CurrentBranches: kurin.Numbering(),
        WantedBranches: request.WantedUlads(),
        Note: request.Note,
        Status: request.Status,
        RequestedByName: requestedByName,
        RequestedAtUtc: request.RequestedAtUtc,
        ReviewedAtUtc: request.ReviewedAtUtc);
}
