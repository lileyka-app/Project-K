using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

/// <summary>Brings an earlier revision back by saving its document again as the newest one.</summary>
public sealed record RestoreKraiProfileRevisionCommand(string KraiCode, int Revision)
    : IRequest<ServiceResult<KraiProfileEditorDto>>;

internal sealed class RestoreKraiProfileRevisionCommandHandler(
    IUnitOfWork unitOfWork,
    KraiProfileRevisionService editor)
    : IRequestHandler<RestoreKraiProfileRevisionCommand, ServiceResult<KraiProfileEditorDto>>
{
    public async Task<ServiceResult<KraiProfileEditorDto>> Handle(RestoreKraiProfileRevisionCommand request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        var source = await unitOfWork.Krais.GetProfileRevisionAsync(code, request.Revision, cancellationToken);
        if (source is null)
        {
            return ServiceResult<KraiProfileEditorDto>.Failure(ResultType.NotFound, KraiErrors.RevisionNotFound, "Revision not found.");
        }

        var latest = await unitOfWork.Krais.GetLatestProfileRevisionAsync(code, cancellationToken);
        return await editor.SaveAsync(
            code,
            latest?.Revision ?? 0,
            KraiProfileRevisionService.TryParse(source.Json),
            $"Відновлено ревізію {source.Revision}",
            cancellationToken);
    }
}
