using FluentValidation;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>What is ahead for the person in the next days, across every kurin they stand in.</summary>
public sealed record GetMyEventsQuery(int Days) : IRequest<ServiceResult<IReadOnlyList<MyEventDto>>>;

internal sealed class GetMyEventsQueryValidator : AbstractValidator<GetMyEventsQuery>
{
    public GetMyEventsQueryValidator()
    {
        RuleFor(q => q.Days).InclusiveBetween(1, 90);
    }
}

internal sealed class GetMyEventsQueryHandler(
    AgendaViewerService scopes,
    AgendaReadService agenda,
    ICurrentUserContext currentUser,
    TimeProvider time,
    IKraiModule profiles)
    : IRequestHandler<GetMyEventsQuery, ServiceResult<IReadOnlyList<MyEventDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<MyEventDto>>> Handle(GetMyEventsQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var until = now.AddDays(request.Days);
        var rows = new List<MyEventDto>();

        foreach (var context in await scopes.GetForCurrentAccountAsync(cancellationToken))
        {
            var kurin = MyKurinRefDto.Of(context.Membership, currentUser.KurinKey);
            var zone = await profiles.ForKurinAsync(context.Membership.KurinKey, cancellationToken);
            var items = await agenda.GetInWindowForViewerAsync(
                context.Viewer, new AgendaWindowModel(now, until, zone, AgendaItemKind.Event, WithAnswers: true), cancellationToken);
            var categories = (await agenda.GetCategoriesAsync(context.Membership.KurinKey, includeArchived: true, cancellationToken))
                .ToDictionary(c => c.AgendaCategoryKey);

            foreach (var item in items)
            {
                var category = item.AgendaCategoryKey is { } key ? categories.GetValueOrDefault(key) : null;

                foreach (var occurrence in item.Occurrences)
                {
                    rows.Add(ToDto(item, kurin, category, occurrence));
                }
            }
        }

        return new ServiceResult<IReadOnlyList<MyEventDto>>(ResultType.Success, rows.OrderBy(r => r.StartUtc).ThenBy(r => r.Title).ToList());
    }

    private static MyEventDto ToDto(AgendaViewerItemModel item, MyKurinRefDto kurin, AgendaCategorySummaryModel? category, AgendaViewerOccurrenceModel occurrence) => new()
    {
        AgendaItemKey = item.AgendaItemKey,
        Kurin = kurin,
        Title = item.Title,
        StartUtc = DateTime.SpecifyKind(occurrence.StartUtc, DateTimeKind.Utc),
        EndUtc = occurrence.EndUtc is { } end ? DateTime.SpecifyKind(end, DateTimeKind.Utc) : null,
        IsAllDay = item.IsAllDay,
        IsRecurring = item.IsRecurring,
        Location = item.Location,
        CategoryName = category?.Name,
        CategoryColorHex = category?.ColorHex,
        CategoryIcon = category?.Icon,
        RsvpRequired = category?.RsvpRequired ?? false,
        MyResponse = occurrence.Answer
    };
}

/// <summary>
/// The person's open tasks across their kurins — only where the next move is theirs: a task handed to
/// them, their part of one done «кожному окремо», a shared one anyone in their гурток may close, one
/// their office answers for. Not the ones they only set for others, nor one their гурток's провід is
/// to close: those they follow on the board, there is nothing here for them to do. A status is movable from here only
/// in the kurin the token acts in — the board's own endpoint does the moving, for that kurin alone.
/// </summary>
public sealed record GetMyTasksQuery : IRequest<ServiceResult<IReadOnlyList<MyTaskDto>>>;

internal sealed class GetMyTasksQueryHandler(
    AgendaViewerService scopes,
    ICurrentUserContext currentUser,
    AgendaReadService agenda)
    : IRequestHandler<GetMyTasksQuery, ServiceResult<IReadOnlyList<MyTaskDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<MyTaskDto>>> Handle(GetMyTasksQuery request, CancellationToken cancellationToken)
    {
        var rows = new List<MyTaskDto>();

        foreach (var context in await scopes.GetForCurrentAccountAsync(cancellationToken))
        {
            var kurin = MyKurinRefDto.Of(context.Membership, currentUser.KurinKey);
            foreach (var item in await agenda.GetTasksForViewerAsync(context.Viewer, cancellationToken))
            {
                if (item.ViewerStatus is not { } status || status == AgendaItemStatus.Done)
                {
                    continue;
                }

                rows.Add(ToRow(item, kurin, status));
            }
        }

        return new ServiceResult<IReadOnlyList<MyTaskDto>>(ResultType.Success, rows
            .OrderBy(r => r.EndUtc ?? r.StartUtc ?? DateTime.MaxValue)
            .ThenBy(r => r.Title)
            .ToList());
    }

    private static MyTaskDto ToRow(AgendaViewerItemModel item, MyKurinRefDto kurin, AgendaItemStatus status) => new()
    {
        AgendaItemKey = item.AgendaItemKey,
        Kurin = kurin,
        Title = item.Title,
        Status = status,
        StartUtc = item.StartUtc is { } start ? DateTime.SpecifyKind(start, DateTimeKind.Utc) : null,
        EndUtc = item.EndUtc is { } end ? DateTime.SpecifyKind(end, DateTimeKind.Utc) : null,
        CanChangeStatus = kurin.IsCurrent && item.CanChangeStatus
    };
}
