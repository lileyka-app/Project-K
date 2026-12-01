using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Import;

/// <summary>
/// An empty roster for this kurin to fill in: one sheet, headings only, the columns its branch asks
/// for. Every heading is one the import recognises, so a filled-in template needs no mapping.
/// </summary>
public sealed record GetRosterImportTemplateQuery(Guid KurinKey) : IRequest<ServiceResult<RegistryFileModel>>;

internal sealed class GetRosterImportTemplateQueryHandler
    : IRequestHandler<GetRosterImportTemplateQuery, ServiceResult<RegistryFileModel>>
{
    private readonly IUnitOfWork _kurinData;
    private readonly ISpreadsheetWriteService _spreadsheet;

    public GetRosterImportTemplateQueryHandler(IUnitOfWork kurinData, ISpreadsheetWriteService spreadsheet)
    {
        _kurinData = kurinData;
        _spreadsheet = spreadsheet;
    }

    public async Task<ServiceResult<RegistryFileModel>> Handle(
        GetRosterImportTemplateQuery request,
        CancellationToken cancellationToken)
    {
        var kurin = await _kurinData.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<RegistryFileModel>();
        }

        var headings = RosterImportRules.TemplateColumnsFor(kurin.Branch).Select(column => column.Heading).ToList();
        var content = _spreadsheet.Write([new SheetTableModel("Склад", headings, [])]);

        return new ServiceResult<RegistryFileModel>(
            ResultType.Success,
            new RegistryFileModel(content, $"import-kurin-{KurinUladRules.InFileName(kurin.Number)}.xlsx"));
    }
}

/// <summary>Reads an uploaded roster and says what it looks like. Writes nothing.</summary>
public sealed record PreviewRosterImportQuery(Guid KurinKey, Stream Content) : IRequest<ServiceResult<RosterImportPreviewDto>>;

internal sealed class PreviewRosterImportQueryHandler
    : IRequestHandler<PreviewRosterImportQuery, ServiceResult<RosterImportPreviewDto>>
{
    /// <summary>
    /// A kurin is dozens of people, not thousands. The cap is here so a wrong file cannot take
    /// the process down, not because anyone would legitimately reach it.
    /// </summary>
    private const int MaxRows = 2_000;

    private readonly ISpreadsheetReadService _reader;
    private readonly IUnitOfWork _kurinData;

    public PreviewRosterImportQueryHandler(ISpreadsheetReadService reader, IUnitOfWork kurinData)
    {
        _reader = reader;
        _kurinData = kurinData;
    }

    public async Task<ServiceResult<RosterImportPreviewDto>> Handle(
        PreviewRosterImportQuery request,
        CancellationToken cancellationToken)
    {
        var kurin = await _kurinData.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<RosterImportPreviewDto>();
        }

        IReadOnlyList<SheetRowDto> rows;
        try
        {
            rows = _reader.Read(request.Content, MaxRows + 1);
        }
        catch (Exception)
        {
            // Anything the spreadsheet library refuses is the same answer to the person holding
            // the file: this is not a workbook we can read.
            return ServiceResult<RosterImportPreviewDto>.Failure(
                ResultType.BadRequest, KurinErrors.UnreadableFile, "This file could not be read as a spreadsheet.");
        }

        if (rows.Count == 0)
        {
            return ServiceResult<RosterImportPreviewDto>.Failure(
                ResultType.BadRequest, KurinErrors.EmptyFile, "The spreadsheet has no rows.");
        }

        var header = rows[0];
        var body = rows.Skip(1).ToList();

        var columns = header.Cells
            .Select((text, index) =>
            {
                var (field, level) = RosterImportRules.Guess(text);
                return new RosterImportColumnDto(
                    index,
                    text,
                    FirstValueIn(body, index),
                    RosterImportRules.Offered(field, kurin.Branch),
                    level);
            })
            .ToList();

        return new ServiceResult<RosterImportPreviewDto>(
            ResultType.Success,
            new RosterImportPreviewDto(columns, body, RosterImportRules.FieldsFor(kurin.Branch)));
    }

    /// <summary>
    /// The first thing actually written in a column, shown next to its heading. A heading alone
    /// is often not enough to tell a date of birth from a date of заприсяження; one real value is.
    /// </summary>
    private static string? FirstValueIn(IReadOnlyList<SheetRowDto> rows, int index)
        => rows
            .Select(row => index < row.Cells.Count ? row.Cells[index] : null)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}
