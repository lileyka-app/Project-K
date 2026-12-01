using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Registry;

/// <summary>
/// The kurin's roster as a spreadsheet, in the columns the caller asked for and in their order.
/// The screen decides what is shown; this only writes it down.
/// </summary>
/// <param name="ColumnIds">
/// Column ids from the registry screen. Unknown ids are dropped rather than failing the export —
/// a column removed from the app should not break a saved choice.
/// </param>
public sealed record ExportRegistryQuery(Guid KurinKey, IReadOnlyList<string> ColumnIds)
    : IRequest<ServiceResult<RegistryFileModel>>;

/// <summary>
/// Writes the roster the caller can already see, as the three sheets the screen shows: юнаки,
/// впорядники, and how many юнаки stand at each ступінь.
/// <para>
/// The people come from <see cref="GetMembersQuery"/> — the read the screen makes — rather than
/// from a read of its own, and that is the point: whatever the roster masks from the caller is
/// masked here too, without this handler knowing the rule. An export that read the table directly
/// would be a way around it.
/// </para>
/// </summary>
internal sealed class ExportRegistryQueryHandler : IRequestHandler<ExportRegistryQuery, ServiceResult<RegistryFileModel>>
{
    private readonly ISender _sender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISpreadsheetWriteService _spreadsheet;
    private readonly TimeProvider _timeProvider;

    public ExportRegistryQueryHandler(
        ISender sender,
        IUnitOfWork unitOfWork,
        ISpreadsheetWriteService spreadsheet,
        TimeProvider timeProvider)
    {
        _sender = sender;
        _unitOfWork = unitOfWork;
        _spreadsheet = spreadsheet;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<RegistryFileModel>> Handle(
        ExportRegistryQuery request,
        CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<RegistryFileModel>();
        }

        var listed = await _sender.Send(new GetMembersQuery(Guid.Empty, request.KurinKey), cancellationToken);
        if (listed.Type != ResultType.Success)
        {
            return new ServiceResult<RegistryFileModel>(listed.Type) { ErrorCode = listed.ErrorCode, ErrorMessage = listed.ErrorMessage };
        }

        var members = listed.Data?.ToList() ?? [];

        var chosen = request.ColumnIds
            .Where(id => RegistryColumnRules.HeaderFor(id) is not null)
            .ToList();

        var people = members
            .OrderBy(member => $"{member.LastName} {member.FirstName}", StringComparer.CurrentCulture)
            .ToList();

        // The people carry only the tags the caller may see; these are just their names.
        var tagNames = (await _unitOfWork.KurinTags.GetForKurinAsync(request.KurinKey, cancellationToken))
            .ToDictionary(tag => tag.KurinTagKey, tag => tag.Name);

        var youth = people.Where(member => !member.IsStaff).ToList();
        var staff = people.Where(member => member.IsStaff).ToList();

        // A senior kurin has no гуртки, so nobody in it is a виховник: one sheet of its члени.
        var sheets = KurinUladRules.IsSenior(kurin.Branch)
            ? new List<SheetTableModel> { Members("Члени", chosen, people, tagNames), Tally(kurin.Branch, people) }
            : new List<SheetTableModel>
            {
                Members("Юнаки", chosen, youth, tagNames),
                // The виховник's own гурток column is dropped: it says where they are placed, which
                // for a виховник is usually nowhere. What is wanted is where they are закріплені,
                // and that column is forced in whether or not the screen had it turned on.
                Members("Впорядники", Staffwise(chosen), staff, tagNames),
                Tally(kurin.Branch, youth)
            };

        var content = _spreadsheet.Write(sheets);
        var stamp = _timeProvider.GetUtcNow().UtcDateTime.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);

        return new ServiceResult<RegistryFileModel>(
            ResultType.Success,
            new RegistryFileModel(content, $"reyestr-kurin-{KurinUladRules.InFileName(kurin.Number)}-{stamp}.xlsx"));
    }

    /// <summary>One sheet of people, in the columns asked for, name first.</summary>
    private static SheetTableModel Members(
        string name,
        IReadOnlyList<string> columnIds,
        IReadOnlyList<MemberDto> people,
        IReadOnlyDictionary<Guid, string> tagNames)
    {
        var headers = new List<string> { "Прізвище та ім'я" };
        headers.AddRange(columnIds.Select(id => RegistryColumnRules.HeaderFor(id)!));

        var rows = people
            .Select(member =>
            {
                var cells = new List<SheetCellModel> { SheetCellModel.Of(FullName(member)) };
                cells.AddRange(columnIds.Select(id => RegistryColumnRules.Read(id, member, tagNames)));
                return (IReadOnlyList<SheetCellModel>)cells;
            })
            .ToList();

        return new SheetTableModel(name, headers, rows);
    }

    /// <summary>The same columns, with placement swapped for закріплення and pulled to the front.</summary>
    private static List<string> Staffwise(IEnumerable<string> columnIds)
        => ["mentoredGroups", .. columnIds.Where(id => id is not ("groupName" or "mentoredGroups"))];

    /// <summary>
    /// How many people stand at each ступінь of the kurin's branch. Counted by the ступінь they have reached — one
    /// person, one row — so the column sums to the юнацтво of the kurin and can be read against
    /// the roster above it. Впорядники are left out: they are counted as кадра, not as юнацтво;
    /// a senior kurin has none and counts all its члени.
    /// </summary>
    private static SheetTableModel Tally(Ulad branch, IReadOnlyList<MemberDto> youth)
    {
        var rows = new List<IReadOnlyList<SheetCellModel>>();

        foreach (var level in PlastLevelRules.TallyFor(branch))
        {
            rows.Add([
                SheetCellModel.Of(RegistryColumnRules.HeaderFor($"level:{level}")),
                SheetCellModel.Count(youth.Count(member => member.LatestPlastLevel == level))
            ]);
        }

        // Everyone whose ступінь is outside this branch's ladder, or who has none recorded at
        // all. Without it the column would not add up to the roster, and a missing ступінь is
        // exactly the thing a провід is looking for in this table.
        var counted = PlastLevelRules.TallyFor(branch).ToHashSet();
        var rest = youth.Count(member => member.LatestPlastLevel is null || !counted.Contains(member.LatestPlastLevel.Value));
        if (rest > 0)
        {
            rows.Add([SheetCellModel.Of("Без ступеня / інший"), SheetCellModel.Count(rest)]);
        }

        rows.Add([SheetCellModel.Of("Разом"), SheetCellModel.Count(youth.Count)]);

        return new SheetTableModel("Чисельність", ["Ступінь", "Кількість"], rows);
    }

    private static string FullName(MemberDto member)
        => NameRules.SurnameFirst(member.LastName, member.FirstName, member.MiddleName);
}

public sealed class GetMembersQuery : IRequest<ServiceResult<IEnumerable<MemberDto>>>
{
    public Guid GroupKey { get; set; }
    public Guid KurinKey { get; set; }
    public GetMembersQuery(Guid groupKey, Guid kurinKey)
    {
        GroupKey = groupKey;
        KurinKey = kurinKey;
    }
}

internal sealed class GetMembersQueryHandler : IRequestHandler<GetMembersQuery, ServiceResult<IEnumerable<MemberDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IIdentityModule _identity;
    private readonly IKurinTagVisibilityService _tagVisibility;

    public GetMembersQueryHandler(
        IUnitOfWork unitOfWork,
        IBlobReadLinkService links,
        IIdentityModule fieldAccess,
        IKurinTagVisibilityService tagVisibility)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _identity = fieldAccess;
        _tagVisibility = tagVisibility;
    }

    public async Task<ServiceResult<IEnumerable<MemberDto>>> Handle(GetMembersQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<MemberListRowModel> rows;
        if (request.KurinKey == Guid.Empty)
        {
            rows = await _unitOfWork.Memberships.GetRosterRowsByGroupAsync(request.GroupKey, cancellationToken);
        }
        else if (request.GroupKey == Guid.Empty)
        {
            rows = await _unitOfWork.Memberships.GetRosterRowsByKurinAsync(request.KurinKey, cancellationToken);
        }
        else
        {
            return ServiceResult<IEnumerable<MemberDto>>.Failure(ResultType.BadRequest, KurinErrors.RosterScopeRequired, "A roster is read for a group or for a kurin, not both.");
        }

        // Read whole and masked here, row by row: the registry export reads through this query too,
        // so whatever a viewer may not see never reaches a sheet either.
        var mask = await _identity.ForViewerAsync(cancellationToken);
        var response = new List<MemberDto>(rows.Count);
        foreach (var row in rows)
        {
            var member = row.ToDto(_links);
            mask.Apply(member, member.UserKey, row.GroupKey);
            response.Add(member);
        }

        await _tagVisibility.FillAsync(request.KurinKey, response, cancellationToken);
        return new ServiceResult<IEnumerable<MemberDto>>(ResultType.Success, response);
    }
}
