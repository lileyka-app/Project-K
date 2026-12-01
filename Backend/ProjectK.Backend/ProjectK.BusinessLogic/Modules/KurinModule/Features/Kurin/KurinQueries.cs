using System.Text.Json.Serialization;
using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>
/// The звіт куреня as a PDF. The heaviest read in the API — it walks membership, offices, probes
/// and badges to compose one document. <paramref name="TimeZone"/> is the reader's IANA zone.
/// </summary>
public sealed record ExportKurinReportPdfQuery(Guid KurinKey, string? TimeZone)
    : IRequest<ServiceResult<KurinReportPdfModel>>;

internal sealed class ExportKurinReportPdfQueryHandler
    : IRequestHandler<ExportKurinReportPdfQuery, ServiceResult<KurinReportPdfModel>>
{
    private readonly KurinReportDataService _reportData;
    private readonly IKurinReportPdfService _renderer;
    private readonly TimeProvider _timeProvider;

    public ExportKurinReportPdfQueryHandler(
        KurinReportDataService reportData,
        IKurinReportPdfService renderer,
        TimeProvider timeProvider)
    {
        _reportData = reportData;
        _renderer = renderer;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<KurinReportPdfModel>> Handle(
        ExportKurinReportPdfQuery request,
        CancellationToken cancellationToken)
    {
        var report = await _reportData.BuildAsync(request.KurinKey, cancellationToken);
        if (report is null)
        {
            return ServiceResult<KurinReportPdfModel>.Failure(
                ResultType.NotFound, KurinErrors.KurinNotFound, "No report data exists for this kurin.");
        }

        var bytes = _renderer.Render(report, request.TimeZone);
        var fileName = $"kurin-{KurinUladRules.InFileName(report.Kurin.Number)}-report-{_timeProvider.GetUtcNow():yyyyMMdd-HHmmss}.pdf";

        return new ServiceResult<KurinReportPdfModel>(ResultType.Success, new KurinReportPdfModel(bytes, fileName));
    }
}

/// <summary>The kurin's «Права й видимість», every cell with its default and lock.</summary>
public sealed record GetKurinAccessPolicyQuery(Guid KurinKey) : IRequest<ServiceResult<KurinAccessPolicyDto>>;

internal sealed class GetKurinAccessPolicyQueryHandler : IRequestHandler<GetKurinAccessPolicyQuery, ServiceResult<KurinAccessPolicyDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityModule _identity;

    public GetKurinAccessPolicyQueryHandler(IUnitOfWork unitOfWork, IIdentityModule policies)
    {
        _unitOfWork = unitOfWork;
        _identity = policies;
    }

    public async Task<ServiceResult<KurinAccessPolicyDto>> Handle(GetKurinAccessPolicyQuery request, CancellationToken cancellationToken)
    {
        if (await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken) is null)
        {
            return KurinErrors.NotFound<KurinAccessPolicyDto>();
        }

        var policy = await _identity.GetAsync(request.KurinKey, cancellationToken);
        return new ServiceResult<KurinAccessPolicyDto>(ResultType.Success, policy.ToDto());
    }
}

public sealed class GetKurinByKeyQuery : IRequest<ServiceResult<KurinDto>>
{
    public Guid KurinKey { get; set; }

    public GetKurinByKeyQuery(Guid kurinKey)
    {
        KurinKey = kurinKey;
    }
}

internal sealed class GetKurinByKeyQueryHandler : IRequestHandler<GetKurinByKeyQuery, ServiceResult<KurinDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IBackendCacheService _cache;
    private readonly IMembershipService _memberships;

    public GetKurinByKeyQueryHandler(IUnitOfWork unitOfWork, IBlobReadLinkService links, IBackendCacheService cache, IMembershipService memberships)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _cache = cache;
        _memberships = memberships;
    }

    public async Task<ServiceResult<KurinDto>> Handle(GetKurinByKeyQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            BackendCacheRules.KurinReads,
            $"by-key:{request.KurinKey}",
            async token =>
            {
                var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, token);

                if (kurin is null)
                {
                    return KurinErrors.NotFound<KurinDto>();
                }

                var headcount = await _memberships.CountCurrentInKurinAsync(request.KurinKey, token);
                var kurinResponse = kurin.ToDto(_links, headcount);

                return new ServiceResult<KurinDto>(ResultType.Success, kurinResponse);
            },
            cancellationToken);
    }
}

public sealed record GetKurinCardSharingQuery(Guid KurinKey) : IRequest<ServiceResult<KurinCardSharingDto>>;

internal sealed class GetKurinCardSharingQueryHandler : IRequestHandler<GetKurinCardSharingQuery, ServiceResult<KurinCardSharingDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetKurinCardSharingQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<KurinCardSharingDto>> Handle(GetKurinCardSharingQuery request, CancellationToken cancellationToken)
    {
        var settings = await _unitOfWork.KurinCardSharing.GetForKurinAsync(request.KurinKey, cancellationToken);
        return new ServiceResult<KurinCardSharingDto>(ResultType.Success, settings.ToDto());
    }
}

public sealed class GetKurinsQuery : IRequest<ServiceResult<IEnumerable<KurinDto>>>
{
}

internal sealed class GetKurinsQueryHandler : IRequestHandler<GetKurinsQuery, ServiceResult<IEnumerable<KurinDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IBackendCacheService _cache;
    private readonly IMembershipService _memberships;

    public GetKurinsQueryHandler(IUnitOfWork unitOfWork, IBlobReadLinkService links, IBackendCacheService cache, IMembershipService memberships)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _cache = cache;
        _memberships = memberships;
    }

    public async Task<ServiceResult<IEnumerable<KurinDto>>> Handle(GetKurinsQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            BackendCacheRules.KurinReads,
            "list",
            async token =>
            {
                var kurins = await _unitOfWork.Kurins.GetAllAsync(token);
                var headcounts = await _memberships.CountCurrentInKurinsAsync(kurins.Select(item => item.KurinKey).ToList(), token);
                var kurinResponses = kurins
                    .Select(item => item.ToDto(_links, headcounts.GetValueOrDefault(item.KurinKey)))
                    .ToList();
                return new ServiceResult<IEnumerable<KurinDto>>(ResultType.Success, kurinResponses);
            },
            cancellationToken);
    }
}
