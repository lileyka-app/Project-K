using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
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
            new RegistryFileModel(content, $"import-kurin-{KurinBranchRules.InFileName(kurin.Number)}.xlsx"));
    }
}
