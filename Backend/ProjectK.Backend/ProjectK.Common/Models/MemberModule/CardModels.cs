using ProjectK.Common.Rules.Shared;

namespace ProjectK.Common.Models.MemberModule;

/// <summary>A shape that carries the values of the край's own card fields.</summary>
public interface ICardExtrasModel
{
    IDictionary<string, string> CardExtras { get; set; }
}

/// <summary>
/// What a провід is shown before taking someone into their kurin: enough to be sure it is the right
/// person, and nothing more. Deliberately no kurins and no contact details — the code is looked up
/// by someone who was given it, and answering "which kurins is this person in" to anyone holding a
/// code would say more about them than they agreed to.
/// </summary>
public sealed record MemberCardModel(
    Guid MemberKey,
    string PublicId,
    string FirstName,
    string LastName,
    string? ProfilePhotoBlobName,
    bool IsPlastunka = false)
{
    public string FullName => NameRules.FirstLast(FirstName, LastName);
}
