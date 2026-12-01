using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>Someone as a kurin holds them, for directory setups: the person and where they stand.</summary>
internal static class KurinPeople
{
    public static KurinMemberModel Of(
        Guid memberKey,
        Guid? userKey,
        Guid kurinKey,
        Guid? groupKey,
        string firstName,
        string lastName,
        string email,
        string? profilePhotoBlobName)
        => new(new MemberSummaryModel(memberKey, userKey, firstName, lastName, email, profilePhotoBlobName), kurinKey, groupKey);

    /// <summary>Someone nameless standing in a kurin, for setups that only ask where.</summary>
    public static KurinMemberModel In(Guid memberKey, Guid kurinKey)
        => Of(memberKey, null, kurinKey, null, string.Empty, string.Empty, string.Empty, null);
}
