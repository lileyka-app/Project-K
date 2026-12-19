import { KurinTagService } from '../../services/kurin-tag-service/kurin-tag.service';
import { KurinTagChipsComponent } from '../kurin-tag-chips/kurin-tag-chips';
import { Component, inject, OnInit, ChangeDetectionStrategy, input, output, effect, untracked, signal } from '@angular/core';
import { MemberService } from '../../services/member-service/member.service';
import { TableModule } from '@openng/optimus-ui/table';
import { InputIconModule } from '@openng/optimus-ui/inputicon';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Router, RouterLink } from '@angular/router';
import { LeadershipService } from '../../services/leadership-service/leadership.service';
import { LeadershipDto, LeadershipHistoryDto } from '../../models/requests/leadership/leadership.dto';
import { MemberLookupDto } from '../../models/requests/member/member-lookup.dto';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { DatePipe } from '@angular/common';
import { ToggleSwitchModule } from '@openng/optimus-ui/toggleswitch';
import { FormsModule } from '@angular/forms';
import { MiniMemberCardComponent } from '../mini-member-card/mini-member-card';
import { UpcomingBirthdaysTileComponent } from '../upcoming-birthdays-tile/upcoming-birthdays-tile';
import { buildUpcomingBirthdays } from '../../functions/upcoming-birthdays.function';
import { compareLeadershipHistoriesByDefault, getLeadershipRoleSortWeight } from '../../functions/leadership-role-order.function';
import { parseOfficeRole } from '../../functions/system-role.function';
import { ProfileVerificationBadgeComponent } from '../profile-verification-badge/profile-verification-badge';
import { EmptyStateComponent } from '../../../../shared/empty-state/empty-state';

import { AuthService } from '../../../authModule/services/auth-service/auth.service';
import { PermissionService } from '../../../authModule/services/permission-service/permission.service';
import { leadershipRoleSeverity, leadershipRoleSeverityForRole, leadershipRoleDisplayName } from '../../functions/leadership-role-display.function';
import { LeadershipRole } from '../../models/enums/leadership-role.enum';

@Component({
  selector: 'app-member-list',
  imports: [
    TableModule,
    InputIconModule,
    IconFieldModule,
    InputTextModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    ToggleSwitchModule,
    FormsModule,
    MiniMemberCardComponent,
    UpcomingBirthdaysTileComponent,
    ProfileVerificationBadgeComponent,
    EmptyStateComponent,
    KurinTagChipsComponent,
    DatePipe,
    RouterLink
],
  templateUrl: './member-list.html',
  styleUrl: './member-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [DatePipe]
})
export class MemberListComponent implements OnInit {
  readonly type = input<'kurin' | 'group' | 'leadership'>('group');
  readonly leadershipType = input<'kurin' | 'group' | 'kv'>('group');
  readonly typeKey = input('');
  /** The list's own «add» button, beside its search; none when the viewer may not add. */
  readonly addLabel = input<string | null>(null);
  readonly add = output<void>();

  private readonly groupCardViewStorageKeyPrefix = 'member-list:group-card-view';
  private readonly upcomingBirthdaysWindowDays = 30;

  private readonly memberService = inject(MemberService);
  private readonly leadershipService = inject(LeadershipService);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  private readonly permissionService = inject(PermissionService);
  private readonly tagService = inject(KurinTagService);

  constructor() {
    // Теги лежать на людях: після зміни тегів склад перечитується, щоб плашки збіглися.
    let seen = this.tagService.revision();
    effect(() => {
      const revision = this.tagService.revision();
      if (revision !== seen && this.type() !== 'leadership') {
        seen = revision;
        untracked(() => this.loadMembers());
      }
    });
  }

  get canSetupLeadership(): boolean {
    return this.permissionService.canSetupLeadership(this.leadershipType());
  }

  readonly membersLookup = signal<MemberLookupDto[]>([]);
  
  readonly leadership = signal<LeadershipDto | null>(null);
  readonly leadershipHistories = signal<LeadershipHistoryDto[]>([]);
  readonly allHistories = signal<LeadershipHistoryDto[]>([]);

  readonly showArchived = signal(false);
  readonly showGroupCardView = signal(false);
  readonly hasUpcomingBirthdays = signal(false);
  readonly memberSearchQuery = signal('');

  ngOnInit(): void {
    const type = this.type();
    if (!type || !this.typeKey()) return;

    switch (type) {
      case 'kurin':
        this.loadMembers();
        break;
      case 'group':
        this.restoreGroupCardViewState();
        this.loadMembers();
        break;
      case 'leadership':
        this.loadLeadership();
        break;
    }
  }

  /**
   * Перечитати склад. Потрібно тим сторінкам, які самі міняють членство — список вантажиться раз
   * при відкритті, і без цього прийнята щойно людина зʼявилась би аж після переходу.
   */
  reload(): void {
    if (this.type() === 'leadership') {
      this.loadLeadership();
      return;
    }

    this.loadMembers();
  }

  private loadMembers(): void {
    const request$ = this.type() === 'kurin' 
      ? this.memberService.getAll(undefined, this.typeKey())
      : this.memberService.getAll(this.typeKey());

    request$.subscribe({
      next: (members) => {
        this.membersLookup.set(members.map(m => ({
          memberKey: m.memberKey,
          userKey: m.userKey,
          userRole: m.userRole,
          firstName: m.firstName,
          lastName: m.lastName,
          middleName: m.middleName,
          fullNameSort: this.getFullNameSortValue(m),
          roleSortWeight: this.getMemberRoleSortWeight(m),
          leadershipHistories: m.leadershipHistories ?? [],
          mentoredGroupNames: m.mentoredGroupNames ?? [],
          profilePhotoUrl: m.profilePhotoUrl,
          latestPlastLevel: m.latestPlastLevel ?? null,
          latestPlastLevelDisplay: m.latestPlastLevelDisplay ?? null,
          isPlastunka: m.isPlastunka ?? false,
          phoneNumber: m.phoneNumber,
          dateOfBirth: m.dateOfBirth,
          birthday: m.birthday,
          profileVerificationStatus: m.profileVerificationStatus,
          profileVerifiedAtUtc: m.profileVerifiedAtUtc,
          profileVerifiedByUserKey: m.profileVerifiedByUserKey,
          profileVerificationNote: m.profileVerificationNote,
          warnings: m.warnings ?? [],
          tagKeys: m.tagKeys ?? []
        })));
        this.hasUpcomingBirthdays.set(buildUpcomingBirthdays(this.membersLookup(), this.upcomingBirthdaysWindowDays).length > 0);
      }
    });
  }

  get upcomingBirthdaysDaysAhead(): number {
    return this.upcomingBirthdaysWindowDays;
  }

  get filteredMembersLookup(): MemberLookupDto[] {
    const query = this.memberSearchQuery().trim().toLowerCase();
    if (!query) {
      return this.membersLookup();
    }

    return this.membersLookup().filter(member => {
      const fullName = `${member.lastName} ${member.firstName} ${member.middleName ?? ''}`.toLowerCase();
      const latestPlastLevel = (member.latestPlastLevelDisplay ?? '').toLowerCase();
      const phoneNumber = (member.phoneNumber ?? '').toLowerCase();

      return fullName.includes(query)
        || latestPlastLevel.includes(query)
        || phoneNumber.includes(query);
    });
  }

  onGroupCardViewToggleChange(): void {
    if (this.type() !== 'group') {
      return;
    }

    this.persistGroupCardViewState();
  }

  private getGroupCardViewStorageKey(): string {
    return `${this.groupCardViewStorageKeyPrefix}:${this.typeKey()}`;
  }

  private restoreGroupCardViewState(): void {
    if (typeof window === 'undefined') {
      return;
    }

    try {
      const savedValue = window.sessionStorage.getItem(this.getGroupCardViewStorageKey());
      if (savedValue === null) {
        return;
      }

      this.showGroupCardView.set(savedValue === 'true');
    } catch {
      // Ignore storage access errors (private mode / blocked storage).
    }
  }

  private persistGroupCardViewState(): void {
    if (typeof window === 'undefined') {
      return;
    }

    try {
      window.sessionStorage.setItem(this.getGroupCardViewStorageKey(), String(this.showGroupCardView()));
    } catch {
      // Ignore storage access errors (private mode / blocked storage).
    }
  }

  private loadLeadership(): void {
    this.leadershipService.getLeadershipByTypeAndKey(this.leadershipType(), this.typeKey()).subscribe({
      next: (leadership) => {
        this.leadership.set(leadership);
        this.allHistories.set(leadership.leadershipHistories);
        this.refreshList();
      }
    });
  }

  refreshList(): void {
    let filtered = [...this.allHistories()];
    if (!this.showArchived()) {
      filtered = filtered.filter(h => !h.endDate);
    }
    filtered.sort(compareLeadershipHistoriesByDefault);
    this.leadershipHistories.set(filtered.map(h => ({
      ...h,
      roleNameUA: this.getRoleDisplayName(h.role, h.member?.isPlastunka)
    })));
  }

  onMemberSelect(member: MemberLookupDto): void {
    if (member) {
      this.router.navigate(['/member', member.memberKey]);
    }
  }

  onMemberRowClick(event: Event, member: MemberLookupDto): void {
    const target = event.target instanceof Element ? event.target : null;
    if (target?.closest('a, button')) {
      return;
    }
    this.onMemberSelect(member);
  }

  onLeadershipSettingsSelect(): void {
    const typeKey = this.typeKey();
    const leadership = this.leadership();
    if (leadership) {
      this.router.navigate(['/leadership', leadership.leadershipKey, this.leadershipType(), this.typeKey()]);
    } else if (this.type() && typeKey) {
      this.router.navigate(['/leadership/create', this.leadershipType(), typeKey]);
    }
  }

  /** Template adapter — the map lives in leadershipRoleDisplay.function.ts. */
  getRoleDisplayName(role: string, female?: boolean | null): string {
    return leadershipRoleDisplayName(role, undefined, !!female);
  }

  /**
   * The offices a member currently holds, one tag each.
   *
   * Only `leadershipHistories` is read. `userRole` names the same office — it is the system role
   * auto-synced from it — so a second tag built from it said "Зв'язковий" twice, and for Впорядник
   * said it twice in two different colours. It can also carry only one office, so it never told us
   * anything the histories did not.
   *
   * The one thing outside the histories is a mentor assignment: a person closed over a гурток is a
   * впорядник without any office, and the КВ panel, the sidebar and the registry already say so.
   * The groups join the seated Впорядник tag when there is one, so the office is not named twice.
   */
  getMemberRoleTags(member: MemberLookupDto): { label: string; severity: 'success' | 'secondary' | 'info' | 'warn' | 'danger' | 'contrast' | undefined | null }[] {
    const active = (member.leadershipHistories ?? [])
      .filter(history => !history.endDate)
      .sort(compareLeadershipHistoriesByDefault);
    const tags = active.map(history => ({
      label: this.getMemberRoleLabel(history, !!member.isPlastunka),
      severity: leadershipRoleSeverity(history)
    }));

    const mentoredGroups = member.mentoredGroupNames ?? [];
    if (!mentoredGroups.length) {
      return tags;
    }

    const label = `${leadershipRoleDisplayName(LeadershipRole.Vykhovnyk, undefined, !!member.isPlastunka)}: ${mentoredGroups.join(', ')}`;
    const seated = active.findIndex(history => history.role === LeadershipRole.Vykhovnyk);
    if (seated >= 0) {
      tags[seated] = { ...tags[seated], label };
    } else {
      tags.push({ label, severity: leadershipRoleSeverityForRole(LeadershipRole.Vykhovnyk) });
    }

    return tags;
  }

  private getFullNameSortValue(member: Pick<MemberLookupDto, 'lastName' | 'firstName' | 'middleName'>): string {
    return `${member.lastName ?? ''} ${member.firstName ?? ''} ${member.middleName ?? ''}`.trim().toLowerCase();
  }

  private getMemberRoleSortWeight(member: Pick<MemberLookupDto, 'userRole' | 'leadershipHistories' | 'mentoredGroupNames'>): number {
    const kvRoleWeight = this.getKvRoleSortWeight(member.userRole);
    const leadershipRoleWeight = (member.leadershipHistories ?? [])
      .filter(history => !history.endDate)
      .reduce(
        (lowest, history) => Math.min(lowest, getLeadershipRoleSortWeight(history.role)),
        Number.MAX_SAFE_INTEGER
      );
    const mentorWeight = member.mentoredGroupNames?.length
      ? getLeadershipRoleSortWeight(LeadershipRole.Vykhovnyk)
      : Number.MAX_SAFE_INTEGER;

    return Math.min(kvRoleWeight, leadershipRoleWeight, mentorWeight);
  }

  private getKvRoleSortWeight(role?: string | null): number {
    const office = parseOfficeRole(role);
    return office ? getLeadershipRoleSortWeight(office.role) : Number.MAX_SAFE_INTEGER;
  }

  private getMemberRoleLabel(history: LeadershipHistoryDto, female: boolean): string {
    // Named by the kurin the office is in, not by the one the list is in.
    const roleName = leadershipRoleDisplayName(history.role, history.kurinKey ?? undefined, female);
    const type = (history.leadershipType ?? '').toLowerCase();
    if (type === 'group' && history.groupName) {
      return `${roleName}: ${history.groupName}`;
    }

    return roleName;
  }

  /** Template adapter — the rule itself lives in leadershipRoleDisplay.function.ts. */
  getRoleSeverity(history: LeadershipHistoryDto) {
    return leadershipRoleSeverity(history);
  }

}
