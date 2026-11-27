using MediatR;
using ProjectK.BusinessLogic.Modules.KraiModule.Rules;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Krais;

/// <summary>
/// Adds a край, such as one Plast registers after this instance was set up. The code is the
/// country's ISO 3166 code where there is one: the phone field takes its country from it.
/// </summary>
public sealed record CreateKraiCommand(string Code, string Name, KraiProfileDocumentDto? Document) : IRequest<ServiceResult<KraiDto>>;

internal sealed class CreateKraiCommandHandler : IRequestHandler<CreateKraiCommand, ServiceResult<KraiDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly IBackendCacheService _cache;
    private readonly ICatalogKraiNameService _catalogNames;

    public CreateKraiCommandHandler(IUnitOfWork unitOfWork, ICurrentUserContext currentUser, IBackendCacheService cache, ICatalogKraiNameService catalogNames)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _cache = cache;
        _catalogNames = catalogNames;
    }

    public async Task<ServiceResult<KraiDto>> Handle(CreateKraiCommand request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.Code) ?? string.Empty;
        if (!KraiProfileJsonRules.IsKraiCode(code))
        {
            return ServiceResult<KraiDto>.Failure(ResultType.BadRequest, KraiErrors.InvalidKraiCode, "A krai code is 2 to 8 lowercase latin letters, like pl or sk.");
        }

        if (KraiNameRules.Clean(request.Name) is not { } name)
        {
            return KraiNameRules.Invalid();
        }

        if (await _unitOfWork.Krais.ExistsAsync(code, cancellationToken))
        {
            return ServiceResult<KraiDto>.Failure(ResultType.Conflict, KraiErrors.KraiExists, $"Krai '{code}' already exists.");
        }

        if (await KraiNameRules.TakenAsync(_unitOfWork, name, except: null, cancellationToken))
        {
            return KraiNameRules.Taken(name);
        }

        // Left to the defaults, a край offers the вмілості marked with its own code, and the
        // catalogue marks only ua and pl: a new край would see none.
        var document = KraiProfileJsonRules.Normalize(request.Document
            ?? new KraiProfileDocumentDto { Catalog = new KraiCatalogDocumentDto { BadgeSources = [Krai.Ukraine] } });
        var errors = KraiProfileJsonRules.Validate(document);
        if (errors.Count > 0)
        {
            return ServiceResult<KraiDto>.Failure(ResultType.BadRequest, KraiErrors.InvalidProfile, string.Join(" ", errors));
        }

        var json = KraiProfileJsonRules.Serialize(document);
        if (json.Length > KraiProfileJsonRules.MaxLength)
        {
            return ServiceResult<KraiDto>.Failure(ResultType.BadRequest, KraiErrors.ProfileTooLarge, "The profile is too large.");
        }

        var now = DateTime.UtcNow;
        var krai = new Krai { Code = code, Name = name, CreatedAtUtc = now };
        _unitOfWork.Krais.Add(krai);
        _unitOfWork.Krais.AddProfileRevision(new KraiProfileRevision
        {
            KraiCode = code,
            Revision = 1,
            SchemaVersion = KraiProfileDocumentDto.CurrentSchemaVersion,
            Json = json,
            CreatedAtUtc = now,
            CreatedByUserKey = _currentUser.UserId,
            Note = "Початковий профіль"
        });

        if (await _unitOfWork.SaveChangesAsync(cancellationToken) <= 0)
        {
            return ServiceResult<KraiDto>.Failure(ResultType.InternalServerError, KraiErrors.NotSaved, "The krai was not saved.");
        }

        // A read of this code before it existed may have cached "no such край".
        _cache.Invalidate(BackendCacheRules.KraiProfileReads);
        _catalogNames.Name(code, name);

        return new ServiceResult<KraiDto>(ResultType.Success, krai.ToDto(kurinCount: 0));
    }
}
