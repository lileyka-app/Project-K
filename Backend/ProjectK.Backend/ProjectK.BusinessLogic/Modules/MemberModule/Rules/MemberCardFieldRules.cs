using System.Globalization;
using ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Rules.KraiModule;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Rules.Shared;
using MemberEntity = ProjectK.Common.Entities.MemberModule.Member;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Rules;

/// <summary>
/// What a край's card fields do to a write from the form: a hidden field keeps what it had, a
/// required one must be filled, and the край's own fields are merged into what the member has.
/// A group of data the writer may not see is not asked for: they could not have filled it.
/// </summary>
internal static class MemberCardFieldRules
{
    private const int MaxValueLength = 200;

    /// <summary>The member's values of the край's own fields once this write lands.</summary>
    public sealed record Outcome(string? CardExtras, string? Error);

    public static Outcome Apply(
        KraiCardFieldsSettingsDto card,
        UpsertMemberProfileCommand request,
        MemberEntity? existing,
        IReadOnlySet<MemberDataGroup>? hiddenFromWriter = null)
    {
        hiddenFromWriter ??= new HashSet<MemberDataGroup>();
        KeepWhatTheFormDidNotSend(card, request, existing);

        var error = TooLongField(request) ?? MissingRequiredField(card, request, hiddenFromWriter);
        if (error is not null)
        {
            return new Outcome(existing?.CardExtras, error);
        }

        var values = KraiCardFieldRules.ReadExtras(existing?.CardExtras);
        error = MergeExtras(card, request, values, hiddenFromWriter.Contains(MemberDataGroup.Extras));
        return error is null
            ? new Outcome(KraiCardFieldRules.WriteExtras(values), null)
            : new Outcome(existing?.CardExtras, error);
    }

    private static void KeepWhatTheFormDidNotSend(KraiCardFieldsSettingsDto card, UpsertMemberProfileCommand request, MemberEntity? existing)
    {
        if (card.ModeOf(KraiCardFieldRules.MiddleName) == KraiCardFieldRules.Hidden)
        {
            request.MiddleName = existing?.MiddleName ?? string.Empty;
        }

        if (card.ModeOf(KraiCardFieldRules.PhoneNumber) == KraiCardFieldRules.Hidden)
        {
            request.PhoneNumber = existing?.PhoneNumber ?? string.Empty;
        }

        // An optional field left empty arrives as null; the phone column takes no nulls.
        request.PhoneNumber ??= string.Empty;

        // Address and school are private: a form that never showed them sends nothing, and that keeps
        // what is stored. An empty value clears it.
        if (card.ModeOf(KraiCardFieldRules.Address) == KraiCardFieldRules.Hidden || request.Address is null)
        {
            request.Address = existing?.Address;
        }

        if (card.ModeOf(KraiCardFieldRules.School) == KraiCardFieldRules.Hidden || request.School is null)
        {
            request.School = existing?.School;
        }

        request.Address = TextRules.TrimOrNull(request.Address);
        request.School = TextRules.TrimOrNull(request.School);

        // Parents' contacts are private the same way, each value on its own.
        var parentsHidden = card.ModeOf(KraiCardFieldRules.Parents) == KraiCardFieldRules.Hidden;
        foreach (var field in ParentContactRules.Fields)
        {
            var sent = field.Get(request);
            var kept = existing is null ? null : field.Get(existing);
            field.Set(request, TextRules.TrimOrNull(parentsHidden || sent is null ? kept : sent));
        }
    }

    private static string? TooLongField(UpsertMemberProfileCommand request)
    {
        var parentNames = new[] { request.MotherFirstName, request.MotherLastName, request.FatherFirstName, request.FatherLastName };
        if (parentNames.Any(name => name?.Length > MaxValueLength))
        {
            return $"Поле «{KraiCardFieldRules.Labels[KraiCardFieldRules.Parents]}» задовге.";
        }

        if (request.Address?.Length > MaxValueLength || request.School?.Length > MaxValueLength)
        {
            var field = request.Address?.Length > MaxValueLength ? KraiCardFieldRules.Address : KraiCardFieldRules.School;
            return $"Поле «{KraiCardFieldRules.Labels[field]}» задовге.";
        }

        return null;
    }

    private static string? MissingRequiredField(
        KraiCardFieldsSettingsDto card,
        UpsertMemberProfileCommand request,
        IReadOnlySet<MemberDataGroup> hiddenFromWriter)
    {
        var missing = new[]
            {
                (Field: KraiCardFieldRules.MiddleName, Value: request.MiddleName, Group: (MemberDataGroup?)null),
                (Field: KraiCardFieldRules.PhoneNumber, Value: request.PhoneNumber, Group: MemberDataGroup.Contacts),
                (Field: KraiCardFieldRules.Address, Value: request.Address, Group: MemberDataGroup.Address),
                (Field: KraiCardFieldRules.School, Value: request.School, Group: MemberDataGroup.Address)
            }
            .Where(field => field.Group is not { } group || !hiddenFromWriter.Contains(group))
            .FirstOrDefault(field => card.ModeOf(field.Field) == KraiCardFieldRules.Required && string.IsNullOrWhiteSpace(field.Value));

        // Required parents' contacts mean at least one parent the kurin can call.
        if (missing.Field is null && card.ModeOf(KraiCardFieldRules.Parents) == KraiCardFieldRules.Required
            && !hiddenFromWriter.Contains(MemberDataGroup.Parents)
            && request.MotherPhone is null && request.FatherPhone is null)
        {
            missing.Field = KraiCardFieldRules.Parents;
        }

        return missing.Field is null ? null : $"Поле «{KraiCardFieldRules.Labels[missing.Field]}» обовʼязкове.";
    }

    private static string? MergeExtras(
        KraiCardFieldsSettingsDto card,
        UpsertMemberProfileCommand request,
        Dictionary<string, string> values,
        bool hiddenFromWriter)
    {
        foreach (var field in card.Extra)
        {
            if (request.CardExtras?.TryGetValue(field.Key, out var sent) == true)
            {
                var value = sent?.Trim() ?? string.Empty;
                if (value.Length > MaxValueLength)
                {
                    return $"Поле «{field.Label}» задовге.";
                }

                if (value.Length > 0 && field.Type == KraiCardFieldRules.Date
                    && !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    return $"Поле «{field.Label}» має бути датою.";
                }

                if (value.Length == 0)
                {
                    values.Remove(field.Key);
                }
                else
                {
                    values[field.Key] = value;
                }
            }

            if (field.Required && !hiddenFromWriter && !values.ContainsKey(field.Key))
            {
                return $"Поле «{field.Label}» обовʼязкове.";
            }
        }

        return null;
    }
}
