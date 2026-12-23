using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Models;

/// <summary>
/// The names a kurin's dues are read with — people by membership, by member and by account — in one
/// read each. The dues module keeps keys only; this is where keys become names, and only for display. Read by <c>DuesReadService</c>.
/// </summary>
internal sealed class DuesNamesModel
{
    private readonly IReadOnlyDictionary<Guid, KurinMembershipModel> _memberships;
    private readonly IReadOnlyDictionary<Guid, string> _byMember;
    private readonly IReadOnlyDictionary<Guid, string> _byAccount;
    private readonly IReadOnlyDictionary<Guid, Guid> _accountOfMember;
    private readonly IReadOnlySet<Guid> _plastunky;

    public DuesNamesModel(
        IReadOnlyDictionary<Guid, KurinMembershipModel> memberships,
        IReadOnlyDictionary<Guid, string> byMember,
        IReadOnlyDictionary<Guid, string> byAccount,
        IReadOnlyDictionary<Guid, Guid> accountOfMember,
        IReadOnlyList<DuesMemberDto> people,
        IReadOnlySet<Guid> plastunky)
    {
        _memberships = memberships;
        _byMember = byMember;
        _byAccount = byAccount;
        _accountOfMember = accountOfMember;
        _plastunky = plastunky;
        Members = people;
    }

    /// <summary>What a personal account in the kurin's own box is called where a гурток's name would stand.</summary>
    public const string KurinBox = "Каса куреня";

    /// <summary>Everyone in the kurin, for pickers.</summary>
    public IReadOnlyList<DuesMemberDto> Members { get; }

    public IReadOnlyDictionary<Guid, KurinMembershipModel> Memberships => _memberships;


    public string OfMembership(Guid membershipKey) =>
        _memberships.TryGetValue(membershipKey, out var m) && _byMember.TryGetValue(m.MemberKey, out var name) ? name : "—";

    /// <summary>Whether the person is a пластунка, so her standing reads «вибула».</summary>
    public bool IsPlastunka(Guid memberKey) => _plastunky.Contains(memberKey);

    public string? OfMember(Guid? memberKey) => memberKey is { } key ? _byMember.GetValueOrDefault(key) : null;

    /// <summary>The account a person signs in with, if they have one — what tag visibility is decided by.</summary>
    public Guid? AccountOf(Guid memberKey) => _accountOfMember.TryGetValue(memberKey, out var key) ? key : null;

    public string? OfAccount(Guid? userKey) => userKey is { } key ? _byAccount.GetValueOrDefault(key) : null;

    public DuesEntryDto ToDto(DuesEntry e) => new()
    {
        DuesEntryKey = e.DuesEntryKey,
        Kind = e.Kind,
        Method = e.Method,
        CounterMethod = e.CounterMethod,
        Amount = e.Amount,
        OccurredOn = e.OccurredOn,
        MembershipKey = e.MembershipKey,
        MemberName = e.MembershipKey is { } mk ? OfMembership(mk) : null,
        CollectedByMemberKey = e.CollectedByMemberKey,
        CollectedByName = OfMember(e.CollectedByMemberKey),
        Note = e.Note,
        IsVerified = e.IsVerified,
        VerifiedAtUtc = e.VerifiedAtUtc,
        VerifiedByName = OfAccount(e.VerifiedByUserKey),
        ReceivedAtUtc = e.ReceivedAtUtc,
        CreatedAtUtc = e.CreatedDate
    };
}
