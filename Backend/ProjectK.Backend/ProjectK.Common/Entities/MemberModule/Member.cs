using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.Shared;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Entities.MemberModule;

/// <summary>
/// A person. Not a person <i>of</i> anywhere — where they belong is said by
/// <see cref="Membership"/>, one row per kurin, and a person may hold several at once or none at
/// all. Everything here is theirs and outlives any of those: leaving a kurin, or the kurin
/// itself being deleted, leaves this record and its history untouched.
/// </summary>
public class Member : Entity, IParentContactsModel
{
    public Guid MemberKey { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The code this person shares so another kurin can find them. Drawn at random when the member
    /// is first saved, never derived from <see cref="MemberKey"/> — see <c>MemberPublicIdRules</c>.
    /// </summary>
    public string PublicId { get; set; } = string.Empty;
    public Guid? UserKey { get; set; }
    public string FirstName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public DateOnly DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? School { get; set; }

    // Parents' contacts, as a kurin reaches a child's family. Private like the address.
    public string? MotherFirstName { get; set; }
    public string? MotherLastName { get; set; }
    public string? MotherPhone { get; set; }
    public string? FatherFirstName { get; set; }
    public string? FatherLastName { get; set; }
    public string? FatherPhone { get; set; }

    /// <summary>
    /// Values of the card fields a край adds, as a JSON object by field key; see
    /// <c>KraiCardFieldRules</c>. Kept when the край drops a field, so bringing it back loses nothing.
    /// </summary>
    public string? CardExtras { get; set; }
    public string? ProfilePhotoBlobName { get; set; }
    public MemberProfileVerificationStatus ProfileVerificationStatus { get; set; } = MemberProfileVerificationStatus.Unverified;
    public DateTime? ProfileVerifiedAtUtc { get; set; }
    public Guid? ProfileVerifiedByUserKey { get; set; }
    public string? ProfileVerificationNote { get; set; }
    /// <summary>
    /// The newest ступінь that counts, kept beside the history for reads that do not load it. A ступінь
    /// that awaits confirmation is left out, so this never says more than the Звʼязковий confirmed.
    /// </summary>
    public PlastLevel? LatestPlastLevel { get; set; }

    /// <summary>
    /// A пластунка rather than a пластун — the one place the card keeps the person's sex. Her ступені,
    /// roles and standing are named by it, and every <see cref="PlastLevelHistory"/> row follows it.
    /// </summary>
    public bool IsPlastunka { get; set; }
    public ICollection<PlastLevelHistory> PlastLevelHistory { get; set; } = new List<PlastLevelHistory>();
    public ICollection<MemberWarning> MemberWarnings { get; set; } = new List<MemberWarning>();
    public ICollection<MemberAward> MemberAwards { get; set; } = new List<MemberAward>();
}
