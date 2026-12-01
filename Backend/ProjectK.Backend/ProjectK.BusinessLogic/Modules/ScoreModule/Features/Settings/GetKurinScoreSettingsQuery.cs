using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Dtos.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

public sealed record GetKurinScoreSettingsQuery(Guid KurinKey) : IRequest<ServiceResult<KurinScoreSettingsDto>>;

internal sealed class GetKurinScoreSettingsQueryHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IAgendaModule agenda)
    : IRequestHandler<GetKurinScoreSettingsQuery, ServiceResult<KurinScoreSettingsDto>>
{
    public async Task<ServiceResult<KurinScoreSettingsDto>> Handle(GetKurinScoreSettingsQuery request, CancellationToken cancellationToken)
    {
        if (await access.RefuseSettingsAsync<KurinScoreSettingsDto>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        var categories = await agenda.GetCategoriesAsync(request.KurinKey, includeArchived: false, cancellationToken);

        return new ServiceResult<KurinScoreSettingsDto>(ResultType.Success, new KurinScoreSettingsDto
        {
            KurinKey = request.KurinKey,
            Algorithm = book.Algorithm,
            AttendanceRates = categories
                .OrderBy(c => c.Name)
                .Select(c => new ScoreAttendanceRateDto
                {
                    AgendaCategoryKey = c.AgendaCategoryKey,
                    CategoryName = c.Name,
                    CategoryColorHex = c.ColorHex,
                    CategoryIcon = c.Icon,
                    Points = book.AttendanceRates.FirstOrDefault(r => r.AgendaCategoryKey == c.AgendaCategoryKey)?.Points ?? 0
                })
                .ToList(),
            Rules = book.Rules
                .Select(r => new ScoreRuleDto { Source = r.Source, Variant = r.Variant, FromDate = r.FromDate, Points = r.Points })
                .ToList(),
            Items = book.Items.Select(i => i.ToDto()).ToList(),
            Stages = book.Stages
                .OrderByDescending(s => s.FromDate)
                .Select(s => new ScoreStageDto { ScoreStageKey = s.ScoreStageKey, Name = s.Name, FromDate = s.FromDate, ToDate = s.ToDate })
                .ToList()
        });
    }
}
