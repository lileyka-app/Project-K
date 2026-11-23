using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>
/// What creating and editing an operation have in common: the checks that need the database, and
/// copying the request onto the row.
/// </summary>
internal sealed class DuesEntryService
{
    private readonly IUnitOfWork _dues;
    private readonly IMembershipDirectory _memberships;
    private readonly IKraiModule _profiles;
    private readonly IDuesKurinShapeService _shape;
    private readonly DuesKraiService _krai;

    public DuesEntryService(IUnitOfWork dues, IMembershipDirectory memberships, IKraiModule profiles, IDuesKurinShapeService shape, DuesKraiService krai)
    {
        _dues = dues;
        _memberships = memberships;
        _profiles = profiles;
        _shape = shape;
        _krai = krai;
    }

    /// <summary>
    /// Why the request cannot stand against this гурток, or null. A personal operation needs someone
    /// with an account here: a youth of the гурток today, or one who was charged here and moved on —
    /// an old debt is still paid to the гурток it arose in.
    /// </summary>
    public async Task<ServiceResult<T>?> CheckForGroupAsync<T>(Common.Entities.KurinModule.Group group, UpsertDuesEntryRequest request, CancellationToken cancellationToken)
    {
        if (request.MembershipKey is { } membershipKey)
        {
            var membership = (await _memberships.GetInKurinAsync(group.KurinKey, cancellationToken))
                .FirstOrDefault(m => m.MembershipKey == membershipKey);
            var standsHere = membership is not null && membership.GroupKey == group.GroupKey && membership.LeftAtUtc is null;
            var chargedHere = membership is not null
                && (await _dues.DuesCharges.GetForKurinAsync(group.KurinKey, cancellationToken))
                    .Any(c => c.MembershipKey == membershipKey && c.GroupKey == group.GroupKey);
            if (!standsHere && !chargedHere)
            {
                return ServiceResult<T>.Failure(ResultType.BadRequest, DuesErrors.NotOfThisGroup, "They have no вкладка in this гурток.");
            }
        }

        return await CheckCollectorAsync<T>(group.KurinKey, request, cancellationToken);
    }

    /// <summary>
    /// Why the request cannot stand against the kurin's own box, or null. Money goes up only the way
    /// the край takes it. A personal operation needs a kurin without
    /// гуртки and someone with an account in its box: a member today, or one charged here who left.
    /// </summary>
    public async Task<ServiceResult<T>?> CheckForKurinAsync<T>(Guid kurinKey, UpsertDuesEntryRequest request, CancellationToken cancellationToken)
    {
        if (!(await _krai.ForKurinAsync(kurinKey, cancellationToken)).Takes(request.Kind))
        {
            return ServiceResult<T>.Failure(ResultType.BadRequest, DuesErrors.DuesTransferOff, "The край does not take вкладка that way.");
        }

        if (request.MembershipKey is { } membershipKey)
        {
            if (!await _shape.IsSeniorAsync(kurinKey, cancellationToken))
            {
                return ServiceResult<T>.Failure(ResultType.BadRequest, DuesErrors.DuesPaidInGroup, "In this kurin people pay their гурток.");
            }

            var membership = (await _memberships.GetInKurinAsync(kurinKey, cancellationToken))
                .FirstOrDefault(m => m.MembershipKey == membershipKey);
            var standsHere = membership is not null && membership.LeftAtUtc is null;
            var chargedHere = membership is not null
                && (await _dues.DuesCharges.GetForKurinAsync(kurinKey, cancellationToken))
                    .Any(c => c.MembershipKey == membershipKey && c.GroupKey is null);
            if (!standsHere && !chargedHere)
            {
                return ServiceResult<T>.Failure(ResultType.BadRequest, DuesErrors.NotOfThisKurin, "They have no вкладка in this kurin.");
            }
        }

        return await CheckCollectorAsync<T>(kurinKey, request, cancellationToken);
    }

    private async Task<ServiceResult<T>?> CheckCollectorAsync<T>(Guid kurinKey, UpsertDuesEntryRequest request, CancellationToken cancellationToken)
    {
        if (request.CollectedByMemberKey is { } collector
            && !(await _memberships.GetCurrentKurinKeysForMemberAsync(collector, cancellationToken)).Contains(kurinKey))
        {
            return ServiceResult<T>.Failure(ResultType.BadRequest, DuesErrors.CollectorNotInKurin, "Whoever collected it has to be of this kurin.");
        }

        return null;
    }

    public static void Apply(DuesEntry entry, UpsertDuesEntryRequest request)
    {
        entry.Kind = request.Kind;
        entry.Method = request.Method;
        entry.CounterMethod = request.Kind == DuesEntryKind.Exchange ? request.CounterMethod : null;
        entry.Amount = request.Amount;
        entry.OccurredOn = request.OccurredOn;
        entry.MembershipKey = DuesEntryRules.PersonalKinds.Contains(request.Kind) ? request.MembershipKey : null;
        entry.CollectedByMemberKey = request.CollectedByMemberKey;
        entry.Note = TextRules.TrimOrNull(request.Note);
    }
}
