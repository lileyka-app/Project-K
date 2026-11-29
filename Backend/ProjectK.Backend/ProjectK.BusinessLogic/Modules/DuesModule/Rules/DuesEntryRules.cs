using System.Text.Json;
using FluentValidation;
using MediatR;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Rules;

/// <summary>
/// What any operation has to satisfy before it reaches a box. Shared by create and update, and by
/// the гурток's box and the kurin's, so none of them can drift apart.
/// <para>
/// Why a гурток's operation can no longer be changed or deleted, if it cannot.
/// </para>
/// <para>
/// Writes the trail an operation leaves: one event per change, with the operation as it stands
/// afterwards. Static on purpose — it has no dependencies, and every dues handler calls it.
/// </para>
/// </summary>
internal static class DuesEntryRules
{
    /// <summary>Kinds that are about one person's вкладка and so need a membership.</summary>
    public static readonly IReadOnlySet<DuesEntryKind> PersonalKinds =
        new HashSet<DuesEntryKind> { DuesEntryKind.Contribution, DuesEntryKind.Refund, DuesEntryKind.Correction };

    /// <summary>Kinds a гурток's box may hold. Handing to the станиця or the край is the kurin's business.</summary>
    public static readonly IReadOnlySet<DuesEntryKind> GroupKinds = new HashSet<DuesEntryKind>
    {
        DuesEntryKind.Contribution, DuesEntryKind.Refund, DuesEntryKind.Correction,
        DuesEntryKind.TransferToKurin, DuesEntryKind.Expense, DuesEntryKind.OtherIncome, DuesEntryKind.Exchange
    };

    /// <summary>
    /// Kinds the kurin's own box may hold. Personal ones only in a kurin without гуртки (checked
    /// against the kurin, not here): elsewhere people pay their гурток, and what reaches the kurin
    /// arrives as a гурток's transfer, not as an operation written here.
    /// </summary>
    public static readonly IReadOnlySet<DuesEntryKind> KurinKinds = new HashSet<DuesEntryKind>
    {
        DuesEntryKind.Expense, DuesEntryKind.OtherIncome, DuesEntryKind.Exchange, DuesEntryKind.TransferToStanytsia,
        DuesEntryKind.TransferToKrai,
        DuesEntryKind.Contribution, DuesEntryKind.Refund, DuesEntryKind.Correction
    };

    public static void Apply(AbstractValidator<UpsertDuesEntryRequest> validator, TimeProvider time, IReadOnlySet<DuesEntryKind> allowedKinds)
    {
        validator.RuleFor(r => r.Kind).IsInEnum().Must(allowedKinds.Contains)
            .WithMessage("This box does not hold that kind of operation.");
        validator.RuleFor(r => r.Method).IsInEnum();
        validator.RuleFor(r => r.Amount).NotEqual(0).WithMessage("An amount is required.");
        validator.RuleFor(r => r.Amount).GreaterThan(0)
            .When(r => r.Kind != DuesEntryKind.Correction)
            .WithMessage("Only a correction may lower a balance.");
        validator.RuleFor(r => r.Amount).PrecisionScale(18, 2, ignoreTrailingZeros: true)
            .WithMessage("Money is kept to the kopiyka.");
        validator.RuleFor(r => r.OccurredOn).NotEmpty();
        validator.RuleFor(r => r.OccurredOn)
            .Must(date => date <= DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime).AddDays(1))
            .WithMessage("An operation cannot be dated in the future.");
        validator.RuleFor(r => r.MembershipKey).NotEmpty()
            .When(r => PersonalKinds.Contains(r.Kind))
            .WithMessage("Say whose вкладка this is.");
        validator.RuleFor(r => r.MembershipKey).Null()
            .When(r => !PersonalKinds.Contains(r.Kind))
            .WithMessage("That kind of operation is not about one person.");
        validator.RuleFor(r => r.CounterMethod).NotNull().NotEqual(r => r.Method)
            .When(r => r.Kind == DuesEntryKind.Exchange)
            .WithMessage("An exchange needs the other side: cash to card or card to cash.");
        validator.RuleFor(r => r.CounterMethod).Null()
            .When(r => r.Kind != DuesEntryKind.Exchange);
        validator.RuleFor(r => r.Note).MaximumLength(500);
    }

    public static ServiceResult<Unit>? Check(DuesEntry entry)
    {
        if (entry.IsVerified)
        {
            return DuesErrors.Locked<Unit>("впорядник");
        }

        // The kurin counted this money as received; changing it here would quietly change the kurin's box.
        if (entry.ReceivedAtUtc.HasValue)
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, DuesErrors.TransferReceived,
                "The kurin treasurer has received this transfer. They have to take the confirmation back first.");
        }

        return null;
    }

    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";
    public const string Verified = "Verified";
    public const string Unverified = "Unverified";
    public const string Received = "Received";
    public const string Unreceived = "Unreceived";

    public static void Record(DuesEntry entry, string action, Guid? actorUserKey, DateTime nowUtc)
    {
        entry.UpdatedDate = nowUtc;
        entry.History.Add(new DuesEntryHistory
        {
            DuesEntryKey = entry.DuesEntryKey,
            Action = action,
            ActorUserKey = actorUserKey,
            OccurredAtUtc = nowUtc,
            Snapshot = JsonSerializer.Serialize(new
            {
                entry.Kind,
                entry.Method,
                entry.CounterMethod,
                entry.Amount,
                entry.OccurredOn,
                entry.MembershipKey,
                entry.CollectedByMemberKey,
                entry.Note,
                entry.VerifiedAtUtc,
                entry.VerifiedByUserKey,
                entry.ReceivedAtUtc,
                entry.ReceivedByUserKey,
                entry.DeletedAtUtc,
                entry.DeletedByUserKey
            })
        });
    }
}
