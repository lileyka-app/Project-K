using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Seeding.Demo;

/// <summary>
/// Senior kurins beside the УПЮ one: Сторожі Горган, one kurin in two гілки (187-й УСП and 173-й
/// УПС), a УСП kurin waiting on its request to join УПС too, and a senior kurin's application on the
/// waitlist. Their Зв'язкові have fixed addresses so the demo can name them:
/// <c>storozhi@projectk.com</c> and <c>vitrolovy@projectk.com</c>.
/// </summary>
public partial class DemoDataSeeder
{
    internal const string OrdenEmail = "storozhi@projectk.com";
    internal const string ChortyEmail = "vitrolovy@projectk.com";

    /// <summary>The Зв'язковий of the УПЮ kurin that shares the Order's number in УСП.</summary>
    internal const string SameNumberYouthEmail = "kurin187@projectk.com";

    private async Task SeedSeniorKurinsAsync(CancellationToken cancellationToken)
    {
        var orden = await EnsureSeniorKurinAsync(
            [new KurinNumberingDto(Ulad.USP, 187), new KurinNumberingDto(Ulad.UPS, 173)],
            "Сторожі Горган",
            "Львів",
            "Старший курінь у двох уладах: 187-й курінь УСП і 173-й курінь УПС. Один склад, одна домівка, "
            + "сходини щочетверга й мандрівки Горганами.",
            cancellationToken);
        var ordenLeader = await EnsureSeniorLeaderAsync(orden.KurinKey, OrdenEmail, "Остап", "Гнатюк", 1979, cancellationToken);
        var ordenMembers = new List<Member>();
        foreach (var (first, last, login, year) in OrdenMembers)
        {
            ordenMembers.Add(await EnsureSeniorMemberAsync(orden.KurinKey, first, last, $"storozhi.{login}@projectk.com", year, cancellationToken));
        }

        // The Order calls its писар «Скриптор»: same role, same rights, its own word.
        orden.RoleNames = KurinRoleRules.Normalize(new Dictionary<string, string?> { [nameof(OfficeRole.Pysar)] = "Скриптор" }, out _);
        var ordenLeadership = await EnsureLeadershipAsync(LeadershipType.Kurin, orden.KurinKey, null, new DateOnly(2025, 9, 1), cancellationToken);
        SeatOffice(ordenLeadership, ordenMembers[1].MemberKey, OfficeRole.Pysar, new DateOnly(2025, 9, 1));
        await SeedOrdenCardsAsync(orden.KurinKey, ordenMembers, cancellationToken);
        await SeedOrdenAwardsAsync(orden.KurinKey, ordenLeader, ordenMembers, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await SeedSeniorDuesAsync(orden, ordenLeader, ordenMembers, ordenLeadership, cancellationToken);

        var chorty = await EnsureSeniorKurinAsync(
            [new KurinNumberingDto(Ulad.USP, 191)],
            "Вітролови",
            "Тернопіль",
            "Курінь УСП. Від минулого року частина куреня вже сеньйори, тож курінь просить і числа в УПС.",
            cancellationToken);
        var chortyLink = await EnsureSeniorLeaderAsync(chorty.KurinKey, ChortyEmail, "Марта", "Ковалишин", 1984, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (!await _dbContext.UladChanges.AnyAsync(r => r.KurinKey == chorty.KurinKey, cancellationToken))
        {
            _dbContext.UladChanges.Add(new UladChange
            {
                KurinKey = chorty.KurinKey,
                RequestedByUserKey = chortyLink.UserKey!.Value,
                UspNumber = 191,
                UpsNumber = 179,
                Note = "Половина куреня вже сеньйори, а число 179 в УПС вільне — підтверджено з краєм.",
                RequestedAtUtc = _now.AddDays(-1)
            });
        }

        await SeedSameNumberYouthKurinAsync(cancellationToken);

        const string applicantEmail = "kulchytskyi@projectk.com";
        if (!await _dbContext.WaitlistEntries.AnyAsync(e => e.Email == applicantEmail, cancellationToken))
        {
            _dbContext.WaitlistEntries.Add(new WaitlistEntry
            {
                WaitlistEntryKey = Guid.NewGuid(),
                FirstName = "Ярема",
                LastName = "Кульчицький",
                Email = applicantEmail,
                PhoneNumber = "+380671234508",
                DateOfBirth = new DateTime(1981, 3, 14, 0, 0, 0, DateTimeKind.Utc),
                Stanytsia = "Івано-Франківськ",
                KraiCode = Krai.Ukraine,
                IsKurinLeaderCandidate = true,
                ClaimedUspNumber = 193,
                ClaimedUpsNumber = 181,
                RequestedAtUtc = _now.AddHours(-5)
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// A УПЮ kurin with the Order's УСП number. Each улад counts its own, so 187-й курінь УПЮ and 187-й
    /// курінь УСП are two kurins, and the admin pages have to keep them apart. Its зв'язкова is a
    /// сеніорка with her вірлиця of 2002 on record: her card shows the сеніорка, and she keeps her own
    /// senior відзначення in this УПЮ kurin.
    /// </summary>
    private async Task SeedSameNumberYouthKurinAsync(CancellationToken cancellationToken)
    {
        var kurin = await EnsureSeniorKurinAsync(
            [new KurinNumberingDto(Ulad.UPYu, 187)],
            "Ярини Березняк",
            "Львів",
            "Курінь УПЮ. Сходини щосуботи в домівці на Личаківській.",
            cancellationToken);
        var leader = await EnsureSeniorLeaderAsync(kurin.KurinKey, SameNumberYouthEmail, "Соломія", "Дмитрук", 1990, cancellationToken);
        if (!await _dbContext.PlastLevelHistories.AnyAsync(h => h.MemberKey == leader.MemberKey, cancellationToken))
        {
            foreach (var (level, on) in new[]
            {
                (PlastLevel.Uchasnyk, new DateOnly(2001, 5, 12)),
                (PlastLevel.Skob, new DateOnly(2002, 7, 20)),
                (PlastLevel.Starshoplastun, new DateOnly(2008, 11, 15)),
                (PlastLevel.Senior, new DateOnly(2015, 4, 26))
            })
            {
                _dbContext.PlastLevelHistories.Add(new PlastLevelHistory { MemberKey = leader.MemberKey, KurinKey = kurin.KurinKey, PlastLevel = level, DateAchieved = on, IsPlastunka = true });
            }

            leader.LatestPlastLevel = PlastLevel.Senior;
            leader.IsPlastunka = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// What a senior card shows besides the kurin and the role: tags (on in senior kurins by default)
    /// and a пересторога still running beside one that has run out, so the card has both kinds.
    /// </summary>
    private async Task SeedOrdenCardsAsync(Guid kurinKey, IReadOnlyList<Member> members, CancellationToken cancellationToken)
    {
        if (await _dbContext.KurinTags.AnyAsync(t => t.KurinKey == kurinKey, cancellationToken))
        {
            return;
        }

        var palette = KurinTagRules.Palette;
        var mountains = new KurinTag { KurinKey = kurinKey, Name = "Мандрівники", ColorHex = palette[0] };
        var council = new KurinTag { KurinKey = kurinKey, Name = "Рада куреня", ColorHex = palette[2] };
        var seniors = new KurinTag { KurinKey = kurinKey, Name = "Сеніори", ColorHex = palette[4] };
        _dbContext.KurinTags.AddRange(mountains, council, seniors);
        foreach (var (member, tag) in new[] { (members[0], mountains), (members[1], council), (members[1], mountains), (members[2], seniors), (members[3], seniors) })
        {
            _dbContext.MemberTags.Add(new MemberTag { KurinTagKey = tag.KurinTagKey, MemberKey = member.MemberKey });
        }

        // Their ступені: старші пластуни, двоє старших уже сеніори.
        var levels = new[] { PlastLevel.Starshoplastun, PlastLevel.Starshoplastun, PlastLevel.Senior, PlastLevel.SeniorPratsi, PlastLevel.Starshoplastun };
        for (var i = 0; i < members.Count; i++)
        {
            members[i].LatestPlastLevel = levels[i % levels.Length];
            _dbContext.PlastLevelHistories.Add(new PlastLevelHistory
            {
                MemberKey = members[i].MemberKey,
                KurinKey = kurinKey,
                PlastLevel = levels[i % levels.Length],
                DateAchieved = DateOnly.FromDateTime(_now.AddYears(-2 - i))
            });
        }

        var issuer = await _dbContext.Users.Where(u => u.Email == OrdenEmail).Select(u => u.Id).FirstAsync(cancellationToken);
        _dbContext.MemberWarnings.AddRange(
            new MemberWarning
            {
                MemberKey = members[0].MemberKey,
                KurinKey = kurinKey,
                Level = MemberWarningLevel.Level1,
                IssuedAtUtc = _now.AddDays(-12),
                ExpiresAtUtc = _now.AddDays(78),
                IssuedByUserKey = issuer
            },
            new MemberWarning
            {
                MemberKey = members[0].MemberKey,
                KurinKey = kurinKey,
                Level = MemberWarningLevel.Level1,
                IssuedAtUtc = _now.AddMonths(-9),
                ExpiresAtUtc = _now.AddMonths(-6),
                IssuedByUserKey = issuer
            });
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The Order's ступені and відзначення as its people would record them: the зв'язковий's whole
    /// senior way, and the пластунки's ступені drawn as theirs. Runs on its own guard, so a stand seeded
    /// before senior відзначення existed gets them too.
    /// </summary>
    private async Task SeedOrdenAwardsAsync(Guid kurinKey, Member leader, IReadOnlyList<Member> members, CancellationToken cancellationToken)
    {
        if (await _dbContext.MemberAwards.AnyAsync(a => a.MemberKey == leader.MemberKey && a.CatalogId != null, cancellationToken))
        {
            return;
        }
        var plastunky = new[] { members[1].MemberKey, members[3].MemberKey };
        members[1].IsPlastunka = true;
        members[3].IsPlastunka = true;
        foreach (var level in await _dbContext.PlastLevelHistories.Where(h => plastunky.Contains(h.MemberKey)).ToListAsync(cancellationToken))
        {
            level.IsPlastunka = true;
        }

        if (!await _dbContext.PlastLevelHistories.AnyAsync(h => h.MemberKey == leader.MemberKey, cancellationToken))
        {
            foreach (var (level, on) in new[]
            {
                (PlastLevel.Skob, new DateOnly(1995, 6, 10)),
                (PlastLevel.Starshoplastun, new DateOnly(1997, 11, 15)),
                (PlastLevel.Senior, new DateOnly(2014, 4, 26)),
                (PlastLevel.SeniorPratsi, new DateOnly(2016, 5, 14))
            })
            {
                _dbContext.PlastLevelHistories.Add(new PlastLevelHistory { MemberKey = leader.MemberKey, KurinKey = kurinKey, PlastLevel = level, DateAchieved = on });
            }

            leader.LatestPlastLevel = PlastLevel.SeniorPratsi;
        }

        MemberAward Award(Member who, string catalogId, DateTime on, string? note = null) => new()
        {
            MemberKey = who.MemberKey,
            KurinKey = kurinKey,
            CatalogId = catalogId,
            DateAcquired = on,
            Note = note,
            Status = BadgeProgressStatus.Confirmed,
            SubmittedAtUtc = on,
            SubmittedByUserKey = who.UserKey
        };

        static MemberAward Pinned(MemberAward award)
        {
            award.IsPinned = true;
            return award;
        }

        _dbContext.MemberAwards.AddRange(
            Award(leader, "usp-hramota-zasluhy", new DateTime(2012, 10, 20, 0, 0, 0, DateTimeKind.Utc), "За табір «Вогні Карпат»"),
            Pinned(Award(leader, "orden-sv-yuriia-bronza", new DateTime(2018, 4, 23, 0, 0, 0, DateTimeKind.Utc))),
            Award(leader, "usp-hramota-zasluhy", new DateTime(2015, 3, 14, 0, 0, 0, DateTimeKind.Utc), "За вишкіл новаків"),
            Award(members[1], "usp-hramota-podiaky", new DateTime(2024, 6, 9, 0, 0, 0, DateTimeKind.Utc)));
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static readonly (string First, string Last, string Login, int Year)[] OrdenMembers =
    [
        ("Богдан", "Лисяк", "lysiak", 1995),
        ("Ірина", "Федорів", "fedoriv", 1998),
        ("Тарас", "Мельничук", "melnychuk", 1972),
        ("Олена", "Ничай", "nychai", 1969),
        ("Андрій", "Савчин", "savchyn", 2001)
    ];

    private async Task<Kurin> EnsureSeniorKurinAsync(
        IReadOnlyCollection<KurinNumberingDto> branches,
        string name,
        string stanytsia,
        string description,
        CancellationToken cancellationToken)
    {
        var main = branches.First();
        var kurin = await _dbContext.Kurins.FirstOrDefaultAsync(
            k => k.KraiCode == Krai.Ukraine && k.Branches.Any(b => b.Branch == main.Branch && b.Number == main.Number),
            cancellationToken);
        if (kurin is null)
        {
            kurin = Kurin.InUlads(branches);
            _dbContext.Kurins.Add(kurin);
        }

        kurin.NamedAfter = name;
        kurin.Stanytsia = stanytsia;
        kurin.RegionOrCountry = "Україна";
        kurin.Description = description;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return kurin;
    }

    /// <summary>The kurin's Зв'язковий: a КВ office, which is where the rights in its settings come from.</summary>
    private async Task<Member> EnsureSeniorLeaderAsync(Guid kurinKey, string email, string firstName, string lastName, int birthYear, CancellationToken cancellationToken)
    {
        var member = await DataSeeder.EnsureMemberAsync(
            _dbContext,
            _userManager,
            new DataSeeder.SeededMember(email, firstName, null, lastName, kurinKey, null, NextPhone(), new DateOnly(birthYear, 5, 12), MembershipKind.Staff, _now.AddYears(-6)),
            cancellationToken);

        var kv = await EnsureLeadershipAsync(LeadershipType.KV, kurinKey, null, new DateOnly(2023, 9, 1), cancellationToken);
        SeatOffice(kv, member.MemberKey, OfficeRole.Zvyazkovyi, new DateOnly(2023, 9, 1));
        return member;
    }

    private async Task<Member> EnsureSeniorMemberAsync(Guid kurinKey, string firstName, string lastName, string email, int birthYear, CancellationToken cancellationToken)
    {
        return await DataSeeder.EnsureMemberAsync(
            _dbContext,
            _userManager,
            new DataSeeder.SeededMember(email, firstName, null, lastName, kurinKey, null, NextPhone(), new DateOnly(birthYear, 2, 3), MembershipKind.Youth, _now.AddYears(-4)),
            cancellationToken);
    }
}
