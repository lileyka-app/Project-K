import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { SkeletonModule } from '@openng/optimus-ui/skeleton';
import { ProgressBarModule } from '@openng/optimus-ui/progressbar';
import { MemberDataGroup, MemberDto } from '../../models/member.dto';
import { MemberService } from '../../services/member-service/member.service';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { DialogModule } from '@openng/optimus-ui/dialog';
import { ConfirmDialogModule } from '@openng/optimus-ui/confirmdialog';
import { ConfirmationService, MenuItem, MessageService } from '@openng/optimus-ui/api';
import { MenuModule } from '@openng/optimus-ui/menu';
import { MenuItemsCache } from '../../functions/menu-items-cache';
import { catchError, finalize, forkJoin, map, of, switchMap } from 'rxjs';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputIconModule } from '@openng/optimus-ui/inputicon';
import { SelectModule } from '@openng/optimus-ui/select';
import { BadgesCatalogService } from '../../services/probes-and-badges/badges-catalog.service';
import { MemberProgressService } from '../../services/probes-and-badges/member-progress.service';
import { ProbesCatalogService } from '../../services/probes-and-badges/probes-catalog.service';
import { buildMemberSkillsSummary, normalizeBadgeProgressStatus, resolveBadgeImageUrl } from '../../functions/member-skills-view-mapper.function';
import { buildMemberProbeRows, probeLine, startedProbeIds } from '../../functions/member-probe-rows-view-mapper.function';
import { MemberSkillsSummaryView } from '../../models/probes-and-badges/member-skills-summary.view';
import { BadgeCatalogItemDto } from '../../models/probes-and-badges/badge-catalog-item.dto';
import { BadgeProgressDto } from '../../models/probes-and-badges/badge-progress.dto';
import { ProbeSummaryDto } from '../../models/probes-and-badges/probe-summary.dto';
import { ProbeProgressDto } from '../../models/probes-and-badges/probe-progress.dto';
import { MemberProbeRowView } from '../../models/probes-and-badges/member-probe-row.view';
import { MemberSkillItemView } from '../../models/probes-and-badges/member-skill-item.view';
import { BadgeProgressStatus } from '../../models/enums/badge-progress-status.enum';
import { ProbeProgressStatus } from '../../models/enums/probe-progress-status.enum';
import { SkillMiniCardComponent } from './components/skill-mini-card/skill-mini-card';
import { BadgeDetailsDialogComponent } from '../../components/badge-details-dialog/badge-details-dialog';
import { BadgeImageBlobService } from '../../services/probes-and-badges/badge-image-blob.service';
import { AuthService } from '../../../authModule/services/auth-service/auth.service';
import { BreadcrumbService } from '../../services/breadcrumb-service/breadcrumb.service';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { MemberWarningDto } from '../../models/member-warning.dto';
import { MemberWarningLevel } from '../../models/enums/member-warning-level.enum';
import { MemberAwardsTileComponent } from './components/member-awards-tile/member-awards-tile';
import { YouthAwardDto, isYouthAward } from '../../models/member-award.dto';
import { MemberSeniorAwardsTileComponent } from './components/member-senior-awards-tile/member-senior-awards-tile';
import { LifeEntriesTileComponent, LifeEntrySave } from './components/life-entries-tile/life-entries-tile';
import { LifeStoryService } from '../../services/life-story/life-story.service';
import { LifeEntryDto, lifeEntryTitle } from '../../models/life-entry.dto';
import { AwardBlock } from './components/award-blocks/award-blocks.function';
import { MemberDegreesTileComponent } from './components/member-degrees-tile/member-degrees-tile';
import { MemberMembershipsTileComponent } from './components/member-memberships-tile/member-memberships-tile';
import { MembershipDto } from '../../models/membership.dto';
import { MembershipKind } from '../../models/enums/membership-kind.enum';
import { EmptyStateComponent } from '../../../../shared/empty-state/empty-state';
import { hasYouthProgram, isSeniorBranch, KURIN_BRANCH_LABELS, KurinBranch } from '../../models/enums/kurin-branch.enum';
import { degreeRows, DegreeRow, SENIOR_LADDER, YOUTH_LADDER } from './components/member-degrees-tile/member-degrees.function';
import { LeadershipHistoryDto } from '../../models/requests/leadership/leadership.dto';
import { leadershipRoleDisplayName, leadershipRoleSeverityForRole, RoleSeverity } from '../../functions/leadership-role-display.function';
import { DuesService } from '../../../duesModule/services/dues-service/dues.service';
import { DuesEntryDto, MemberDuesAccountDto, MemberDuesDto } from '../../../duesModule/models/group-dues.dto';
import { duesAmountLabel, money, quarterLabel } from '../../../duesModule/functions/dues-format.function';
import { DUES_ENTRY_KIND_LABELS, duesStandingLabel } from '../../../duesModule/models/dues.enums';
import { MemberAwardService, UpsertMemberAwardRequest } from '../../services/member-award-service/member-award.service';
import { EntityService } from '../../../authModule/services/entity-service/entity.service';
import { PermissionService } from '../../../authModule/services/permission-service/permission.service';
import { getBadgeProgressStatusLabel, getProbeProgressStatusLabel } from '../../functions/progress-status-labels.function';
import { isUsableKey } from '../../../../shared/functions/is-usable-key.function';
import { KurinService } from '../../services/kurin-service/kurin.service';
import { cardExtraLines, cardFieldMode, CardFieldsDto, DEFAULT_CARD_FIELDS, StandardCardField } from '../../models/card-fields.dto';
import { GroupService } from '../../services/group-service/group.service';
import { MembershipService } from '../../services/membership-service/membership.service';
import { GroupDto } from '../../models/group.dto';
import { ProfileVerificationBadgeComponent } from '../../components/profile-verification-badge/profile-verification-badge';
import { formatUtcDateTime, parseUtcDateTime } from '../../../../shared/functions/utc-date-time.function';
import { failureDetail } from '../../../../shared/functions/failure-detail.function';
import { emailHref, phoneHref } from '../../../../shared/functions/contact-href.function';
import { formatPhone } from '../../../../shared/functions/phone.function';
import { TileBoardComponent } from '../../../../shared/tile-board/tile-board';
import { TileDefDirective } from '../../../../shared/tile-board/tile-def.directive';
import { kurinBranchesName, kurinLabel, kurinName } from '../../../../shared/functions/kurin-label.function';
import { initials } from '../../../dashboardModule/functions/greeting.function';
import { MemberWarningsDialogComponent } from './components/member-warnings-dialog/member-warnings-dialog';
import { MemberProfileVerificationStatus } from '../../models/enums/member-profile-verification-status.enum';
import { MemberAbilitiesDto, NO_ABILITIES } from '../../models/member-abilities.dto';
import { MemberTagsEditorComponent } from '../../components/member-tags-editor/member-tags-editor';
import { HonoursService } from '../../services/honours-service/honours.service';
import { PlastLevel } from '../../models/enums/plast-level.enum';
import { MenuEndDirective } from '../../../../shared/menu-end/menu-end.directive';

/** The stages of a life story and their ladders; the day of joining Пласт opens the УПЮ one. */
const LIFE_LADDERS: readonly { branch: KurinBranch; ladder: readonly PlastLevel[] }[] = [
  { branch: KurinBranch.UPYu, ladder: [PlastLevel.Entry, ...YOUTH_LADDER] },
  { branch: KurinBranch.USP, ladder: [PlastLevel.Starshoplastun] },
  { branch: KurinBranch.UPS, ladder: SENIOR_LADDER.filter(level => level !== PlastLevel.Starshoplastun) }
];

@Component({
  selector: 'app-member-card',
  imports: [
    MenuEndDirective,
    DatePipe,
    SkeletonModule,
    ProgressBarModule,
    ButtonModule,
    TagModule,
    DialogModule,
    ConfirmDialogModule,
    FormsModule,
    InputTextModule,
    IconFieldModule,
    InputIconModule,
    SelectModule,
    TooltipModule,
    MenuModule,
    SkillMiniCardComponent,
    BadgeDetailsDialogComponent,
    MemberAwardsTileComponent,
    MemberSeniorAwardsTileComponent,
    LifeEntriesTileComponent,
    MemberDegreesTileComponent,
    MemberMembershipsTileComponent,
    ProfileVerificationBadgeComponent,
    MemberWarningsDialogComponent,
    TileBoardComponent,
    TileDefDirective,
    MemberTagsEditorComponent,
    EmptyStateComponent,
    RouterLink
  ],
  providers: [ConfirmationService],
  templateUrl: './member-card.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './member-card.css'
})
export class MemberCardComponent implements OnInit {
  route = inject(ActivatedRoute);
  router = inject(Router);
  memberService = inject(MemberService);
  duesService = inject(DuesService);
  badgesCatalogService = inject(BadgesCatalogService);
  probesCatalogService = inject(ProbesCatalogService);
  memberProgressService = inject(MemberProgressService);
  badgeImageBlobService = inject(BadgeImageBlobService);
  authService = inject(AuthService);
  entityService = inject(EntityService);
  permissionService = inject(PermissionService);
  // The catalogue's ступені, named and drawn for a пластун or a пластунка, for the life story's list.
  private readonly honours = toSignal(inject(HonoursService).all(), { initialValue: [] });
  kurinService = inject(KurinService);
  groupService = inject(GroupService);
  membershipService = inject(MembershipService);
  messageService = inject(MessageService);
  confirmationService = inject(ConfirmationService);
  breadcrumbService = inject(BreadcrumbService);
  memberAwardService = inject(MemberAwardService);

  readonly member = signal<MemberDto | null>(null);
  /** What the member's край asks of the card; the card as it always was until it loads. */
  readonly cardFields = signal<CardFieldsDto>(DEFAULT_CARD_FIELDS);
  readonly memberKey = signal<string | null>(null);
  readonly skillsSummary = signal<MemberSkillsSummaryView>(this.createEmptySkillsSummary());
  readonly probeRows = signal<MemberProbeRowView[]>([]);
  readonly allBadgesCatalog = signal<BadgeCatalogItemDto[]>([]);
  /** The вмілості the member's kurin is offered by its край; the whole catalogue stays for what they already have. */
  readonly offeredBadges = signal<BadgeCatalogItemDto[]>([]);
  readonly memberships = signal<MembershipDto[]>([]);
  /** Інші курені того, хто дивиться, куди з членств можна перейти. Читаються, лише коли людина стоїть ще деінде. */
  readonly reachableKurinKeys = signal<string[]>([]);
  readonly switchingKurinTo = signal<string | null>(null);
  readonly groupOptions = signal<GroupDto[]>([]);
  readonly selectedGroupKey = signal<string | null>(null);
  readonly movingMembership = signal<MembershipDto | null>(null);
  readonly isMoveToGroupDialogVisible = signal(false);
  readonly isMovingToGroup = signal(false);
  readonly badgeProgresses = signal<BadgeProgressDto[]>([]);

  readonly isMembershipsLoading = signal(false);
  readonly membershipsLoadFailed = signal(false);

  /** Their вкладка here; null until read, and stays null when they have none or it is not ours to see. */
  /** The вишколи, табори and заходи the person wrote into their own life story. */
  readonly lifeEntries = signal<LifeEntryDto[]>([]);
  readonly lifeSaving = signal(false);
  readonly lifePdfLoading = signal(false);
  private readonly lifeStory = inject(LifeStoryService);

  readonly dues = signal<MemberDuesDto | null>(null);
  readonly isDuesLoading = signal(false);
  readonly money = (amount: number): string => money(amount, this.dues()?.currency, this.dues()?.numberLocale);
  readonly quarterLabel = quarterLabel;
  private readonly memberLoaded = signal(false);
  private readonly membershipsSettled = signal(false);
  private readonly youthProgressRequested = signal(false);
  readonly isSkillsLoading = signal(false);
  readonly skillsLoadFailed = signal(false);
  readonly isProbesLoading = signal(false);
  readonly probesLoadFailed = signal(false);
  readonly isAllSkillsDialogVisible = signal(false);
  readonly isAddSkillDialogVisible = signal(false);
  readonly isBadgeDetailsVisible = signal(false);
  readonly badgeDetailsId = signal<string | null>(null);
  readonly isSubmittingSkill = signal(false);
  readonly submittingBadgeId = signal<string | null>(null);
  readonly inlineModerationBadgeId = signal<string | null>(null);

  readonly addSkillSearchTerm = signal('');
  readonly addSkillVisibleCount = signal(12);
  readonly addSkillErrorMessage = signal<string | null>(null);
  readonly addSkillSuccessMessage = signal<string | null>(null);
  readonly inlineModerationMessage = signal<string | null>(null);
  readonly inlineModerationSeverity = signal<'success' | 'warn' | 'error'>('success');
  readonly canManageMemberActions = signal(false);
  /**
   * What the kurin's policy lets the viewer do to this member: which перестороги to give and cancel,
   * which відзначення to confirm, whether to review вмілості and read the journal. Nothing until read.
   */
  readonly abilities = signal<MemberAbilitiesDto>(NO_ABILITIES);
  readonly profileVerificationEnabled = signal(false);
  readonly profileVerificationSubmitting = signal(false);
  /** Ключ ступеня, відповідь на який їде на сервер. */
  readonly levelAnswering = signal<string | null>(null);
  readonly isWarningsDialogVisible = signal(false);
  private readonly moreMenuCache = new MenuItemsCache();

  readonly addSkillPageSize = 12;
  readonly warningLevels = [
    MemberWarningLevel.Level1,
    MemberWarningLevel.Level2,
    MemberWarningLevel.Level3
  ];
  /** Нові теги людини після збереження в редакторі тегів. */
  onTagsChanged(tagKeys: string[]): void {
    this.member.update(member => member && { ...member, tagKeys });
  }

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      this.memberKey.set(params.get('memberKey'));
      this.refreshData();
    });
  }

  refreshData(): void {
    const memberKey = this.memberKey();
    if (!memberKey) {
      return;
    }

    this.memberLoaded.set(false);
    this.membershipsSettled.set(false);
    this.youthProgressRequested.set(false);

    this.memberService.getByKey(memberKey).subscribe({
      next: (member) => {
        this.member.set(member);
        this.memberLoaded.set(true);
        this.tryLoadYouthProgress(memberKey);
        if (isUsableKey(member.groupKey)) {
          this.breadcrumbService.setParam('groupKey', member.groupKey);
        }
        this.updateMemberAccess(member.memberKey ?? this.memberKey());
        this.loadProfileVerificationToggle(member);
        this.loadCardFields(member);
      },
      error: (error) => {
        console.error('Error fetching member:', error);
        if (isUsableKey(this.member()?.groupKey)) {
          this.router.navigate(['/group', this.member()?.groupKey], { replaceUrl: true });
        }
        else this.router.navigate(['/panel'], { replaceUrl: true });
      }
    });

    this.loadMemberships(memberKey);
    this.dues.set(null);
    this.loadAbilities(memberKey);
    if (this.isLifeView) {
      this.loadLifeEntries();
    }
  }

  /** Quietly: without an answer the card simply offers none of the policy's actions. The вкладка waits for it. */
  private loadAbilities(memberKey: string): void {
    this.abilities.set(NO_ABILITIES);
    this.memberService.getAbilities(memberKey).subscribe({
      next: abilities => {
        this.abilities.set(abilities);
        if (abilities.dues) {
          this.loadDues(memberKey);
        }
      },
      error: () => this.abilities.set(NO_ABILITIES)
    });
  }

  /** Only when the abilities say the viewer may read it; a refusal after that still stays quiet. */
  private loadDues(memberKey: string): void {
    this.isDuesLoading.set(true);
    this.dues.set(null);
    this.duesService.getMemberDues(memberKey).subscribe({
      next: dues => {
        this.dues.set(dues.hasAccount || dues.elsewhere?.length ? dues : null);
        this.isDuesLoading.set(false);
      },
      error: () => {
        this.dues.set(null);
        this.isDuesLoading.set(false);
      }
    });
  }

  openGroupDues(groupKey: string): void {
    this.router.navigate(['/group', groupKey, 'dues']);
  }

  /** Whose вкладка this is: the kurin and the person's line in it, «Сторожі Горган · УПС». */
  get duesKurinLine(): string | null {
    const here = this.memberships().find(m => m.kurinKey === this.dues()?.kurinKey && m.isCurrent)
      ?? this.memberships().find(m => m.kurinKey === this.dues()?.kurinKey);
    return here ? this.kurinWithLine(here.kurinNumber, here.kurinNamedAfter, here.branch) : null;
  }

  /** The person's other kurins, each by its name and their line there, with the balance in its own currency. */
  get duesElsewhere(): { key: string; kurin: string; balance: number; amount: string }[] {
    return (this.dues()?.elsewhere ?? []).map(other => ({
      key: other.kurinKey,
      kurin: this.kurinWithLine(other.kurinNumber, other.kurinNamedAfter, other.branch),
      balance: other.balance,
      amount: this.signedMoney(other.balance, other.currency, other.numberLocale)
    }));
  }

  /** «сплачено», a debt as it is, a surplus with its plus. */
  private signedMoney(balance: number, currency: string, locale: string): string {
    if (balance === 0) return 'сплачено';
    const amount = money(balance, currency, locale);
    return balance > 0 ? `+${amount}` : amount;
  }

  private kurinWithLine(number: number | null | undefined, namedAfter: string | null | undefined, branch: KurinBranch): string {
    const kurin = isSeniorBranch(branch) && namedAfter ? namedAfter : kurinLabel(number ?? null, branch);
    return `${kurin} · ${KURIN_BRANCH_LABELS[branch]}`;
  }

  get duesEntriesPreview(): DuesEntryDto[] {
    return (this.dues()?.entries ?? []).slice(0, 3);
  }

  duesKindLabel(entry: DuesEntryDto): string {
    return DUES_ENTRY_KIND_LABELS[entry.kind];
  }

  readonly duesAmountLabel = (entry: DuesEntryDto): string => duesAmountLabel(entry, this.dues()?.currency, this.dues()?.numberLocale);

  /**
   * Проби й вмілості чекають і на людину, і на її членства: гілку дають ступінь і курінь. Старшим
   * цього на картці немає — їхнє юнацтво житиме в пластовому життєписі, — тож і питати не варто.
   */
  private tryLoadYouthProgress(memberKey: string): void {
    if (!this.memberLoaded() || !this.membershipsSettled() || this.youthProgressRequested()) {
      return;
    }

    this.youthProgressRequested.set(true);
    if (!this.showsYouthRecord) {
      return;
    }

    this.loadSkills(memberKey);
    this.loadProbes(memberKey);
  }

  private loadMemberships(memberKey: string): void {
    this.isMembershipsLoading.set(true);
    this.membershipsLoadFailed.set(false);
    this.memberService.getMemberships(memberKey).subscribe({
      next: memberships => {
        this.memberships.set(memberships);
        this.isMembershipsLoading.set(false);
        this.membershipsSettled.set(true);
        this.tryLoadYouthProgress(memberKey);
        this.loadReachableKurins(memberships);
      },
      error: () => {
        this.memberships.set([]);
        this.membershipsLoadFailed.set(true);
        this.isMembershipsLoading.set(false);
        this.membershipsSettled.set(true);
        this.tryLoadYouthProgress(memberKey);
      }
    });
  }

  private loadReachableKurins(memberships: MembershipDto[]): void {
    if (!memberships.some(m => m.isCurrent && m.kurinKey !== this.scopedKurinKey)) {
      this.reachableKurinKeys.set([]);
      return;
    }
    this.authService.getKurinScopeOptions().subscribe({
      next: options => this.reachableKurinKeys.set(options.map(o => o.kurinKey)),
      error: () => this.reachableKurinKeys.set([])
    });
  }

  /** Інший курінь відкривається після перемикання токена: сторінка куреня показує той, у якому діє сесія. */
  openMembershipKurin(membership: MembershipDto): void {
    if (this.switchingKurinTo()) {
      return;
    }
    this.switchingKurinTo.set(membership.kurinKey);
    this.authService.setKurinScope(membership.kurinKey).subscribe({
      next: () => {
        this.switchingKurinTo.set(null);
        this.router.navigate(['/kurin']);
      },
      error: (error: unknown) => {
        this.switchingKurinTo.set(null);
        this.messageService.add({
          severity: 'error',
          summary: 'Не вдалося перейти',
          detail: failureDetail(error, `${kurinName(membership.kurinNumber)} лишився недосяжним. Спробуй ще раз.`)
        });
      }
    });
  }

  /** The phone as it reads: +420 777 123 456. */
  get phoneText(): string {
    return formatPhone(this.member()?.phoneNumber);
  }

  get phoneLink(): string | null {
    return phoneHref(this.member()?.phoneNumber);
  }

  /** Mother's and father's lines on the card, only those with something filled in. */
  get parentLines(): { label: string; name: string; phone: string; phoneLink: string | null }[] {
    const member = this.member();
    if (!member || !this.showsField('parents')) {
      return [];
    }

    return [
      { label: 'Мама', first: member.motherFirstName, last: member.motherLastName, phone: member.motherPhone },
      { label: 'Тато', first: member.fatherFirstName, last: member.fatherLastName, phone: member.fatherPhone }
    ]
      .map(parent => ({
        label: parent.label,
        name: [parent.first, parent.last].filter(Boolean).join(' '),
        phone: formatPhone(parent.phone),
        phoneLink: phoneHref(parent.phone)
      }))
      .filter(parent => parent.name || parent.phone);
  }

  /** Чи сервер приховав цю групу даних від того, хто дивиться. */
  hides(group: MemberDataGroup): boolean {
    return this.member()?.hiddenData?.includes(group) ?? false;
  }

  /** День і місяць народження («17.05»), коли рік приховано, а день народження — ні. */
  get birthdayText(): string | null {
    const match = /^(\d{2})-(\d{2})$/.exec(this.member()?.birthday ?? '');
    return match ? `${match[2]}.${match[1]}` : null;
  }

  get emailLink(): string | null {
    return emailHref(this.member()?.email);
  }

  /** Членство в курені, де людину дивляться; перше чинне, якщо такого немає. */
  get membershipHere(): MembershipDto | null {
    return this.memberships().find(m => m.isCurrent && m.kurinKey === this.member()?.kurinKey)
      ?? this.memberships().find(m => m.isCurrent)
      ?? null;
  }

  /**
   * Картка старшого куреня: у курені УСП чи УПС своя розкладка — членство й роль, відзначення
   * старших, перестороги, теги, вкладка — а не юнацька з прихованими плитками.
   */
  get isSeniorKurinCard(): boolean {
    return isSeniorBranch(this.membershipHere?.branch);
  }

  /**
   * Старша людина: улад, який каже сервер (підтверджений старший ступінь або курінь УСП/УПС, де її дивимось),
   * або закрите юнацтво. Сеніор, що веде УПЮ-курінь, теж старший.
   */
  get isSeniorPerson(): boolean {
    return isSeniorBranch(this.member()?.ulad) || this.isClosedYouthRecord;
  }

  /** Плитка старших відзначень: на старшій картці й на картці старшої людини в УПЮ-курені. */
  get showsSeniorAwards(): boolean {
    return !this.isLifeView && this.isSeniorPerson;
  }

  /** У старшому курені вносить і провід; в УПЮ-курені старша людина вносить лише собі, і лише повнолітня. */
  get canAddSeniorAwards(): boolean {
    return this.isSeniorKurinCard ? this.canEditMember : this.isOwnCard && !!this.member()?.isAdult;
  }

  /** Назва куреня першою; без назви — його гілки. */
  get seniorKurinName(): string {
    const here = this.membershipHere;
    return here?.kurinNamedAfter || kurinLabel(here?.kurinNumber ?? null, here?.branch);
  }

  /** Гілки під назвою: «5-й курінь УСП · 20-й курінь УПС». */
  get seniorKurinBranches(): string | null {
    const here = this.membershipHere;
    if (!here?.kurinNamedAfter) return null;
    return here.numbering?.length ? kurinBranchesName(here.numbering) : kurinLabel(here.kurinNumber, here.branch);
  }

  /** Чинні ролі людини — у проводі куреня й у КВ, назвами, які дав їм курінь. */
  get currentOffices(): LeadershipHistoryDto[] {
    return (this.member()?.leadershipHistories ?? [])
      .filter(office => !office.endDate && office.leadershipType?.toLowerCase() !== 'group' && this.inThisKurin(office));
  }

  /** Перестороги на плитці: чинні першими, далі останні з минулих. */
  get warningRows(): { key: string; level: string; issued: string; state: string; active: boolean }[] {
    const now = Date.now();
    return [...(this.member()?.warnings ?? [])]
      .map(warning => {
        // Lifted by someone is «знято»; one the system closed when it ran out has no one behind it.
        const revoked = !!warning.revokedAtUtc && !!warning.revokedByUserKey;
        const active = !warning.revokedAtUtc && this.parseUtcDate(warning.expiresAtUtc) > now;
        const stillRuns = active ? `ще ${this.getWarningDaysLeft(warning.expiresAtUtc)} дн.` : 'минула';
        const state = revoked ? 'знято' : stillRuns;
        return { key: warning.memberWarningKey, level: `${this.getWarningLevelLabel(warning.level)} пересторога`, issued: warning.issuedAtUtc, state, active };
      })
      .sort((a, b) => Number(b.active) - Number(a.active) || this.parseUtcDate(b.issued) - this.parseUtcDate(a.issued))
      .slice(0, 5);
  }

  /** Проби, вмілості й відзначення УПЮ ведуться лише юнацтву: улад каже сервер. */
  get hasYouthProgram(): boolean {
    return hasYouthProgram(this.member()?.ulad);
  }

  /**
   * «Пластовий життєпис» (`/member/:key/life`): той самий компонент, але про всю історію людини, а
   * не про те, хто вона зараз. Юнацьке старшого живе тут, бо з картки воно прибране (`BRANCH-02`).
   */
  get isLifeView(): boolean {
    return this.route.snapshot.data['view'] === 'life';
  }

  /** Плитки проби, вмілостей і відзначень УПЮ: юнакові на картці, будь-кому в життєписі. */
  get showsYouthRecord(): boolean {
    return this.hasYouthProgram || this.isLifeView;
  }

  /** Звʼязковий куреня, у якому людина стоїть зараз, — той, хто виправляє її минуле. */
  get isZvyazkovyiHere(): boolean {
    const auth = this.authService.getAuthStateValue?.();
    return this.permissionService.canManageWholeKurin()
      && !!auth?.kurinKey
      && this.memberships().some(m => m.isCurrent && m.kurinKey === auth.kurinKey);
  }

  /**
   * Юнацтво старшого в життєписі лише для перегляду: життєпис відкривається тільки власникові, а проби,
   * вмілості й відзначення УПЮ людина собі не ставить. У юнака все лишається як на картці.
   */
  get youthRecordLocked(): boolean {
    return this.isLifeView && this.isClosedYouthRecord;
  }

  /**
   * The server's line (`StandsInSeniorKurinAsync`): someone who stands in a УСП or УПС kurin and is no
   * longer a юнак in any УПЮ kurin. While a юнацьке membership in an УПЮ kurin is open, they are a юнак.
   */
  get isClosedYouthRecord(): boolean {
    const current = this.memberships().filter(m => m.isCurrent);
    const senior = current.some(m => isSeniorBranch(m.branch) || (m.numbering ?? []).some(n => isSeniorBranch(n.branch)));
    const youthInUpyu = current.some(m => m.kind === MembershipKind.Youth && m.branch === KurinBranch.UPYu);
    return senior && !youthInUpyu;
  }

  /**
   * An УПЮ відзначення is added only in an УПЮ kurin (AWARD-02, the owner kept it so): a senior's
   * life story shows what is there and changes nothing.
   */
  get canEditYouthAwards(): boolean {
    return this.canEditMember && !this.youthRecordLocked;
  }

  /**
   * Усі ступені з датами, по етапах: УПЮ → УСП → УПС, кожен з назвою й рисунком із каталогу для
   * пластуна чи пластунки (`degreeRows`, як на плитці картки). Картка показує лише найвищий.
   */
  get lifeStages(): { branch: string; levels: DegreeRow[] }[] {
    const histories = (this.member()?.plastLevelHistories ?? []).filter(history => !history.awaitsConfirmation);
    const honours = this.honours();
    return LIFE_LADDERS
      .map(stage => ({
        branch: KURIN_BRANCH_LABELS[stage.branch],
        levels: degreeRows(histories, stage.ladder, honours).map(row => ({ ...row, title: row.level === PlastLevel.Entry ? 'Вступ до Пласту' : row.title }))
      }))
      .filter((stage, index) => index === 0 || stage.levels.length > 0);
  }

  /** Ступені виправляє Звʼязковий куреня, у якому людина зараз, і сама людина; юнакові — як на картці. */
  get canCorrectLevels(): boolean {
    return this.canEditMember && (this.hasYouthProgram || this.isZvyazkovyiHere || this.isOwnCard);
  }

  /** Старший ступінь, що чекає, підтверджує Звʼязковий куреня, де людина стоїть, — і не собі. */
  get canConfirmLevels(): boolean {
    return this.isZvyazkovyiHere && !this.isOwnCard;
  }

  confirmLevel(levelKey: string): void {
    const memberKey = this.member()?.memberKey;
    if (!memberKey || this.levelAnswering()) return;
    this.levelAnswering.set(levelKey);
    this.memberService.confirmLevel(memberKey, levelKey)
      .pipe(finalize(() => this.levelAnswering.set(null)))
      .subscribe({ next: () => this.refreshData() });
  }

  rejectLevel(levelKey: string): void {
    const memberKey = this.member()?.memberKey;
    if (!memberKey || this.levelAnswering()) return;
    this.confirmationService.confirm({
      header: 'Відхилити ступінь?',
      message: 'Ступінь зникне з картки.',
      icon: 'pi pi-times-circle',
      rejectButtonProps: { label: 'Скасувати', severity: 'secondary', outlined: true },
      acceptButtonProps: { label: 'Відхилити', severity: 'danger' },
      accept: () => {
        this.levelAnswering.set(levelKey);
        this.memberService.rejectLevel(memberKey, levelKey)
          .pipe(finalize(() => this.levelAnswering.set(null)))
          .subscribe({ next: () => this.refreshData() });
      }
    });
  }

  /** Усі ролі людини в усіх куренях, найновіші першими, з куренем, де їх тримали. */
  get lifeOffices(): { key: string; label: string; kurin: string; period: string }[] {
    return [...(this.member()?.leadershipHistories ?? [])]
      .sort((a, b) => (b.startDate ?? '').localeCompare(a.startDate ?? ''))
      .map(office => ({
        key: office.leadershipHistoryKey ?? `${office.role}-${office.startDate}`,
        label: office.groupName ? `${this.officeLabel(office)} · ${office.groupName}` : this.officeLabel(office),
        kurin: this.kurinOfOffice(office),
        period: `${this.formatDate(office.startDate)} – ${office.endDate ? this.formatDate(office.endDate) : 'зараз'}`
      }));
  }

  private kurinOfOffice(office: LeadershipHistoryDto): string {
    const membership = this.memberships().find(m => m.kurinKey === office.kurinKey);
    if (!membership) return '';
    return isSeniorBranch(membership.branch) && membership.kurinNamedAfter ? membership.kurinNamedAfter : kurinLabel(membership.kurinNumber, membership.branch);
  }

  /** Архів куреня, де людина стоїть, — там виправляють її ролі й членства. */
  get archiveKurinKey(): string | null {
    const kurinKey = this.authService.getAuthStateValue?.()?.kurinKey ?? null;
    return kurinKey && this.permissionService.canReadArchive() && this.memberships().some(m => m.kurinKey === kurinKey)
      ? kurinKey
      : null;
  }

  openArchive(): void {
    if (this.archiveKurinKey) {
      this.router.navigate(['/kurin/registry/archive']);
    }
  }

  /**
   * Чинні ролі в КВ — там, де людина у виховному проводі: впорядник, зв'язковий. Ролі куреня й
   * гуртка сюди не йдуть — це юнацькі ролі.
   */
  get staffOffices(): LeadershipHistoryDto[] {
    return (this.member()?.leadershipHistories ?? [])
      .filter(office => !office.endDate && office.leadershipType?.toLowerCase() === 'kv' && this.inThisKurin(office));
  }

  /** Гуртки, за якими людина закріплена виховником у курені, де її дивимось. */
  get mentoredGroupNames(): string[] {
    return this.member()?.mentoredGroupNames ?? [];
  }

  /**
   * Ті самі гуртки для показу. Ключ лишається тільки тоді, коли гуртки з куреня, у якому діє той,
   * хто дивиться: сторінка гуртка іншого куреня його не впустить.
   */
  get mentoredGroups(): { groupKey: string | null; name: string }[] {
    const member = this.member();
    const linkable = !!member?.kurinKey && member.kurinKey === this.scopedKurinKey;
    const groups = member?.mentoredGroups;
    if (groups?.length) {
      return groups.map(g => ({ groupKey: linkable ? g.groupKey : null, name: g.name }));
    }
    return this.mentoredGroupNames.map(name => ({ groupKey: null, name }));
  }

  /** Named by the kurin the office is in: a Писар of one kurin is not another kurin's «Скриптор». */
  officeLabel(office: LeadershipHistoryDto): string {
    return leadershipRoleDisplayName(office.role, office.kurinKey ?? undefined, !!this.member()?.isPlastunka);
  }

  /** «переведена», «вибула» for a пластунка; nothing for one who is still here. */
  duesStanding(account: MemberDuesAccountDto): string | null {
    return duesStandingLabel(account.standing, this.member()?.isPlastunka);
  }

  /** Whether the office is in the kurin the card is read in; one with no kurin known counts. */
  private inThisKurin(office: LeadershipHistoryDto): boolean {
    const member = this.member();
    return !office.kurinKey || !member?.kurinKey || office.kurinKey === member.kurinKey;
  }

  officeSeverity(role: string): RoleSeverity {
    return leadershipRoleSeverityForRole(role);
  }

  /**
   * Курінь, у якому здобуто, — за ключем. Порожньо, поки людина знає лише один курінь: підписувати
   * кожну нагороду тим самим числом означало б додати шуму й нічого не пояснити.
   */
  get kurinStamps(): Record<string, string> {
    if (this.memberships().length < 2) {
      return {};
    }

    return this.memberships().reduce<Record<string, string>>((stamps, membership) => {
      stamps[membership.kurinKey] = this.membershipKurinLabel(membership);
      return stamps;
    }, {});
  }

  /** A kurin in a line of text: a senior kurin by its own name, else by its number in its гілка. */
  private membershipKurinLabel(membership: MembershipDto): string {
    return (isSeniorBranch(membership.branch) && membership.kurinNamedAfter) || kurinLabel(membership.kurinNumber, membership.branch);
  }

  /** Курінь, у якому дивиться той, хто дивиться. Дії над членством можливі тільки в ньому. */
  get scopedKurinKey(): string | null {
    return this.authService.getAuthStateValue()?.kurinKey ?? null;
  }

  openMoveToGroup(membership: MembershipDto): void {
    this.movingMembership.set(membership);
    this.selectedGroupKey.set(membership.groupKey ?? null);
    this.isMoveToGroupDialogVisible.set(true);
    this.groupService.getAllByKurinKey(membership.kurinKey).subscribe({
      next: groups => this.groupOptions.set(groups),
      error: () => this.groupOptions.set([])
    });
  }

  saveMoveToGroup(): void {
    const membership = this.movingMembership();
    const memberKey = this.memberKey();
    if (!membership || !memberKey) {
      return;
    }

    this.isMovingToGroup.set(true);
    this.membershipService
      .moveToGroup(membership.kurinKey, memberKey, this.selectedGroupKey())
      .subscribe({
        next: () => {
          this.isMovingToGroup.set(false);
          this.isMoveToGroupDialogVisible.set(false);
          this.refreshData();
        },
        error: (error: unknown) => {
          this.isMovingToGroup.set(false);
          this.messageService.add({
            severity: 'error',
            summary: 'Не вдалося перевести',
            detail: failureDetail(error)
          });
        }
      });
  }

  confirmLeaveKurin(membership: MembershipDto): void {
    // Борг з людиною не йде: спершу сплатити повністю. Сервер однаково відмовить, але краще
    // сказати це до натискання, а не тостом після.
    const dues = this.dues();
    if (dues && dues.kurinKey === membership.kurinKey && dues.owedToLeave > 0) {
      this.showDebtBlocksRelease(this.money(dues.owedToLeave));
      return;
    }

    this.confirmationService.confirm({
      header: 'Вивести з куреня',
      // Це не видалення людини, і про це варто сказати прямо: саме страх втратити історію
      // змушував провід тримати в курені тих, хто давно пішов.
      message: `Членство (${this.membershipKurinLabel(membership)}) буде закрите. Людина, її проби, `
        + 'вмілості й відзначення лишаються — вони належать їй, а не куреню.',
      icon: 'pi pi-sign-out',
      acceptLabel: 'Вивести',
      rejectLabel: 'Скасувати',
      acceptButtonProps: { label: 'Вивести', severity: 'danger' },
      rejectButtonProps: { label: 'Скасувати', severity: 'secondary', outlined: true },
      accept: () => this.leaveKurin(membership)
    });
  }

  private leaveKurin(membership: MembershipDto): void {
    const memberKey = this.memberKey();
    if (!memberKey) {
      return;
    }

    this.membershipService.leave(membership.kurinKey, memberKey).subscribe({
      // Картки виведеної людини курінь більше не відкриває — вона тепер серед колишніх в архіві реєстру.
      next: () => {
        this.messageService.add({
          severity: 'success',
          summary: 'Людину виведено',
          detail: 'Вона тепер серед колишніх в архіві реєстру. Акаунт і вся історія лишаються в неї.'
        });
        this.router.navigate(['/kurin/registry/archive'], { queryParams: { former: 1 }, replaceUrl: true });
      },
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.error?.error === 'MemberOwesDues') {
          this.showDebtBlocksRelease(null);
          return;
        }

        this.messageService.add({
          severity: 'error',
          summary: 'Не вдалося вивести',
          detail: failureDetail(error)
        });
      }
    });
  }

  private showDebtBlocksRelease(owed: string | null): void {
    this.confirmationService.confirm({
      header: 'Спершу — вкладка',
      message: (owed ? `Людина винна куреню ${owed} за квартали, що минули. ` : 'Людина винна куреню вкладку за квартали, що минули. ')
        + 'Борг не переходить разом із нею: вивести можна, коли вкладку сплачено повністю.',
      icon: 'pi pi-wallet',
      acceptLabel: 'Зрозуміло',
      acceptButtonProps: { label: 'Зрозуміло', severity: 'secondary' },
      rejectVisible: false
    });
  }

  get hasAnySkills(): boolean {
    return this.confirmedSkillsCount > 0 || this.pendingSkillsCount > 0;
  }

  /** The УПЮ відзначення, by level; a senior one is on the senior tile. */
  get youthAwards(): YouthAwardDto[] {
    return (this.member()?.awards ?? []).filter(isYouthAward);
  }

  get canEditMember(): boolean {
    return this.canManageMemberActions();
  }

  /** The card of whoever is looking: nobody verifies or warns themselves. */
  get isOwnCard(): boolean {
    const auth = this.authService.getAuthStateValue?.();
    const member = this.member();
    return !!member
      && ((!!auth?.memberKey && auth.memberKey === member.memberKey)
        || (!!auth?.userKey && auth.userKey === member.userKey));
  }

  get currentUserKey(): string | null {
    return this.authService.getAuthStateValue?.()?.userKey ?? null;
  }

  get canManageProfileVerification(): boolean {
    return this.canEditMember && this.profileVerificationEnabled() && !this.isOwnCard && this.permissionService.isReviewer();
  }

  /** «Верифікувати» stands by «Редагувати» only while the profile waits for it; taking it back is rare and sits under «Ще». */
  get needsProfileVerification(): boolean {
    return this.canManageProfileVerification && !this.isProfileVerified;
  }

  get hasHeadActions(): boolean {
    return this.canEditMember || this.needsProfileVerification || this.moreMenuItems.length > 0;
  }

  /** The rarer actions: «Зняти верифікацію», «Перестороги», «Журнал дій» on someone; «Пластовий життєпис» on one's own card. */
  get moreMenuItems(): MenuItem[] {
    const canUnverify = this.canManageProfileVerification && this.isProfileVerified;
    return this.moreMenuCache.get(
      [canUnverify, this.profileVerificationSubmitting(), this.canManageWarnings, this.journalKurinKey, this.member()?.memberKey, this.isOwnCard && !this.isLifeView],
      () => this.buildMoreMenuItems(canUnverify));
  }

  private buildMoreMenuItems(canUnverify: boolean): MenuItem[] {
    const items: MenuItem[] = [];
    if (canUnverify) {
      items.push({
        label: 'Зняти верифікацію',
        icon: 'pi pi-undo',
        disabled: this.profileVerificationSubmitting(),
        command: () => this.onProfileVerificationAction()
      });
    }
    if (this.canManageWarnings) {
      items.push({ label: 'Перестороги', icon: 'pi pi-exclamation-triangle', command: () => this.openWarnings() });
    }
    if (this.journalKurinKey) {
      items.push({ label: 'Журнал дій', icon: 'pi pi-history', command: () => this.openJournal() });
    }
    if (this.isOwnCard && !this.isLifeView) {
      items.push({ label: 'Пластовий життєпис', icon: 'pi pi-book', command: () => this.openLife() });
    }
    return items;
  }

  private loadLifeEntries(): void {
    this.lifeStory.entries().subscribe({
      next: entries => this.lifeEntries.set(entries),
      error: () => this.lifeEntries.set([])
    });
  }

  onSaveLifeEntry({ key, request }: LifeEntrySave): void {
    this.lifeSaving.set(true);
    this.lifeStory.save(key, request).subscribe({
      next: saved => {
        this.lifeEntries.set([...this.lifeEntries().filter(e => e.memberLifeEntryKey !== saved.memberLifeEntryKey), saved]);
        this.lifeSaving.set(false);
      },
      error: () => this.lifeSaving.set(false)
    });
  }

  onDeleteLifeEntry(key: string): void {
    const entry = this.lifeEntries().find(e => e.memberLifeEntryKey === key);
    this.confirmationService.confirm({
      header: 'Видалити запис?',
      message: entry ? `«${lifeEntryTitle(entry)}» зникне з життєпису.` : 'Запис зникне з життєпису.',
      icon: 'pi pi-trash',
      rejectButtonProps: { label: 'Скасувати', severity: 'secondary', outlined: true },
      acceptButtonProps: { label: 'Видалити', severity: 'danger' },
      accept: () => {
        this.lifeStory.remove(key).subscribe({
          next: () => this.lifeEntries.set(this.lifeEntries().filter(e => e.memberLifeEntryKey !== key))
        });
      }
    });
  }

  /** The whole life story as one PDF, from where the person started to where they stand. */
  downloadLifePdf(): void {
    if (this.lifePdfLoading()) return;
    this.lifePdfLoading.set(true);
    this.lifeStory.downloadPdf().subscribe({
      next: response => {
        if (response.body) {
          const match = response.headers.get('content-disposition')?.match(/filename\*?=(?:UTF-8''|")?([^";]+)/i);
          const url = window.URL.createObjectURL(response.body);
          const anchor = document.createElement('a');
          anchor.href = url;
          anchor.download = match?.[1] ? decodeURIComponent(match[1]) : 'zhyttiepys.pdf';
          document.body.appendChild(anchor);
          anchor.click();
          anchor.remove();
          window.URL.revokeObjectURL(url);
        }
        this.lifePdfLoading.set(false);
      },
      error: () => this.lifePdfLoading.set(false)
    });
  }

  openLife(): void {
    const key = this.member()?.memberKey ?? this.memberKey();
    this.router.navigate(['/member', key, 'life']);
  }

  /** Back from the life story to the card it belongs to. */
  openCard(): void {
    const key = this.member()?.memberKey ?? this.memberKey();
    this.router.navigate(['/member', key]);
  }

  openWarnings(): void {
    this.isWarningsDialogVisible.set(true);
  }

  get canManageWarnings(): boolean {
    const warnings = this.abilities().warnings;
    return !!this.member() && !this.isOwnCard && (warnings.give.length > 0 || warnings.cancel !== 'None');
  }

  /** The journal of the kurin the viewer acts in, filtered to this member; null when it is not theirs to read. */
  get journalKurinKey(): string | null {
    return this.abilities().journal && this.member() ? this.scopedKurinKey : null;
  }

  openJournal(): void {
    const kurinKey = this.journalKurinKey;
    if (!kurinKey || !this.memberKey()) {
      return;
    }
    this.router.navigate(['/kurin', kurinKey, 'journal'], { queryParams: { member: this.memberKey() } });
  }

  get isProfileVerified(): boolean {
    return this.member()?.profileVerificationStatus === MemberProfileVerificationStatus.VerifiedCurrent;
  }

  onProfileVerificationAction(): void {
    const member = this.member();
    if (!member || !this.canManageProfileVerification || this.profileVerificationSubmitting()) {
      return;
    }

    const verified = this.isProfileVerified;
    this.confirmationService.confirm({
      header: verified ? 'Зняти верифікацію' : 'Верифікувати профіль',
      message: verified
        ? 'Профіль знову чекатиме перевірки.'
        : 'Підтвердити, що дані в профілі правильні?',
      icon: verified ? 'pi pi-times-circle' : 'pi pi-verified',
      rejectButtonProps: { label: 'Скасувати', severity: 'secondary', outlined: true },
      acceptButtonProps: verified
        ? { label: 'Зняти', severity: 'danger' }
        : { label: 'Верифікувати' },
      accept: () => {
        this.profileVerificationSubmitting.set(true);
        const request = verified
          ? this.memberService.resetProfileVerification(member.memberKey)
          : this.memberService.verifyProfile(member.memberKey, null);
        request.pipe(finalize(() => this.profileVerificationSubmitting.set(false))).subscribe({
          next: updated => {
            this.member.set({
              ...member,
              profileVerificationStatus: updated.profileVerificationStatus,
              profileVerifiedAtUtc: updated.profileVerifiedAtUtc,
              profileVerifiedByUserKey: updated.profileVerifiedByUserKey,
              profileVerificationNote: updated.profileVerificationNote
            });
            this.messageService.add({ severity: 'success', summary: verified ? 'Верифікацію знято.' : 'Профіль верифіковано.' });
          },
          error: (error: unknown) => this.messageService.add({
            severity: 'error',
            summary: verified ? 'Верифікацію не знято' : 'Профіль не верифіковано',
            detail: (error as { status?: number })?.status === 400
              ? 'Верифікацію профілів вимкнено для цього куреня.'
              : failureDetail(error)
          })
        });
      }
    });
  }

  onWarningsChanged(): void {
    const memberKey = this.memberKey();
    if (!memberKey) {
      return;
    }
    this.memberService.getByKey(memberKey).subscribe(member => this.member.set(member));
  }

  get photoInitials(): string {
    return initials(this.member()?.firstName, this.member()?.lastName);
  }

  /** Переводити в гурток і виводити з куреня — справа Звʼязкового, не впорядника, і не над собою. */
  get canManagePlacement(): boolean {
    return this.permissionService.canManageWholeKurin() && !this.isOwnCard;
  }

  get profileVerifiedAtDisplay(): string | null {
    return formatUtcDateTime(this.member()?.profileVerifiedAtUtc);
  }

  private updateMemberAccess(memberKey: string | null): void {
    if (!memberKey) {
      this.canManageMemberActions.set(false);
      return;
    }

    this.entityService.checkEntityAccess('member', memberKey, 'Update').subscribe({
      next: (canUpdate) => {
        this.canManageMemberActions.set(canUpdate);
      },
      error: () => {
        this.canManageMemberActions.set(false);
      }
    });
  }

  private loadCardFields(member: MemberDto): void {
    this.cardFields.set(DEFAULT_CARD_FIELDS);
    if (isUsableKey(member.kurinKey)) {
      this.kurinService.getCardFields(member.kurinKey!).subscribe(card => this.cardFields.set(card));
    }
  }

  /** A field the member's край leaves off the card is not shown as «не вказано» either. */
  showsField(field: StandardCardField): boolean {
    return cardFieldMode(this.cardFields(), field) !== 'hidden';
  }

  get cardExtras(): { key: string; label: string; value: string }[] {
    return cardExtraLines(this.cardFields(), this.member()?.cardExtras);
  }

  private loadProfileVerificationToggle(member: MemberDto): void {
    this.profileVerificationEnabled.set(false);
    if (!isUsableKey(member.kurinKey)) {
      return;
    }

    this.kurinService.getByKey(member.kurinKey!).subscribe({
      next: (kurin) => {
        this.profileVerificationEnabled.set(kurin.profileVerificationEnabled ?? false);
      },
      error: () => {
        this.profileVerificationEnabled.set(false);
      }
    });
  }

  get confirmedSkillsCount(): number {
    return this.skillsSummary().recentConfirmed.length;
  }

  get pendingSkillsCount(): number {
    return this.skillsSummary().pendingConfirmation.length;
  }

  get completedProbesCount(): number {
    return this.probeRows().filter(row => !row.isDisabled && !row.hasNoPoints && row.isCompleted).length;
  }

  get activeProbesCount(): number {
    return this.probeRows().filter(row => !row.isDisabled && !row.hasNoPoints).length;
  }

  get filteredAddSkillCandidates(): BadgeCatalogItemDto[] {
    const normalizedQuery = this.addSkillSearchTerm().trim().toLowerCase();
    const source = [...this.offeredBadges()].sort((left, right) => left.title.localeCompare(right.title, 'uk'));

    if (!normalizedQuery) {
      return source;
    }

    return source.filter(item =>
      item.title.toLowerCase().includes(normalizedQuery)
      || item.specialization.toLowerCase().includes(normalizedQuery)
      || item.country.toLowerCase().includes(normalizedQuery)
    );
  }

  get visibleAddSkillCandidates(): BadgeCatalogItemDto[] {
    return this.filteredAddSkillCandidates.slice(0, this.addSkillVisibleCount());
  }

  get hasMoreAddSkillCandidates(): boolean {
    return this.filteredAddSkillCandidates.length > this.addSkillVisibleCount();
  }

  get hasActiveWarnings(): boolean {
    return this.getActiveWarnings().length > 0;
  }

  get activeWarningLevel(): MemberWarningLevel | null {
    const activeWarnings = this.getActiveWarnings();
    if (!activeWarnings.length) {
      return null;
    }

    return activeWarnings
      .map(warning => warning.level)
      .sort((left, right) => this.getWarningLevelWeight(right) - this.getWarningLevelWeight(left))[0];
  }

  get warningTooltip(): string {
    const activeWarning = this.getActiveWarnings()
      .sort((left, right) => this.getWarningLevelWeight(right.level) - this.getWarningLevelWeight(left.level))[0];

    if (!activeWarning) {
      return '';
    }

    const levelLabel = this.getWarningLevelLabel(activeWarning.level);
    const daysLeft = this.getWarningDaysLeft(activeWarning.expiresAtUtc);
    return `Поточна пересторога: ${levelLabel}. Залишилось днів: ${daysLeft}.`;
  }

  getWarningDotActive(level: MemberWarningLevel): boolean {
    if (!this.activeWarningLevel) {
      return false;
    }

    return this.getWarningLevelWeight(level) <= this.getWarningLevelWeight(this.activeWarningLevel);
  }

  private getWarningLevelWeight(level: MemberWarningLevel): number {
    switch (level) {
      case MemberWarningLevel.Level3: return 3;
      case MemberWarningLevel.Level2: return 2;
      case MemberWarningLevel.Level1: return 1;
      default: return 0;
    }
  }

  private getActiveWarnings(): MemberWarningDto[] {
    const warnings = this.member()?.warnings ?? [];
    const now = Date.now();

    return warnings.filter(warning =>
      !warning.revokedAtUtc &&
      this.parseUtcDate(warning.expiresAtUtc) > now
    );
  }

  private parseUtcDate(value: string | null | undefined): number {
    if (!value) {
      return 0;
    }

    return parseUtcDateTime(value)?.getTime() ?? 0;
  }

  private getWarningLevelLabel(level: MemberWarningLevel): string {
    switch (level) {
      case MemberWarningLevel.Level1:
        return 'Перша';
      case MemberWarningLevel.Level2:
        return 'Друга';
      case MemberWarningLevel.Level3:
        return 'Третя';
      default:
        return 'Пересторога';
    }
  }

  private getWarningDaysLeft(expiresAtUtc: string): number {
    const expiresAt = this.parseUtcDate(expiresAtUtc);
    const diffMs = expiresAt - Date.now();
    return Math.max(0, Math.ceil(diffMs / 86400000));
  }

  openAllSkillsDialog(): void {
    this.addSkillSuccessMessage.set(null);
    this.addSkillErrorMessage.set(null);
    this.inlineModerationMessage.set(null);
    this.isAllSkillsDialogVisible.set(true);
  }

  openAddSkillDialog(): void {
    this.addSkillErrorMessage.set(null);
    this.addSkillSuccessMessage.set(null);
    this.addSkillSearchTerm.set('');
    this.addSkillVisibleCount.set(this.addSkillPageSize);
    this.isAddSkillDialogVisible.set(true);
  }

  onAddSkillSearchTermChange(): void {
    this.addSkillVisibleCount.set(this.addSkillPageSize);
  }

  loadMoreAddSkillCandidates(): void {
    this.addSkillVisibleCount.update(value => value + (this.addSkillPageSize));
  }

  get canOpenSkillsReview(): boolean {
    const kurinKey = this.member()?.kurinKey || this.authService.getAuthStateValue()?.kurinKey;
    return this.permissionService.canReviewSkills() && this.abilities().badges.review && !!kurinKey;
  }

  /** Confirming and removing a вмілість here: the kurin lets the viewer review this member's. */
  get canInlineModerateSkills(): boolean {
    return this.abilities().badges.review && !!this.memberKey();
  }

  get isInlineModerationBusy(): boolean {
    return this.inlineModerationBadgeId() !== null;
  }

  canSubmitBadge(badgeId: string): boolean {
    const existing = this.badgeProgresses().find(item => item.badgeId === badgeId);
    if (!existing) {
      return true;
    }

    const normalizedStatus = normalizeBadgeProgressStatus(existing.status);
    return normalizedStatus === BadgeProgressStatus.Rejected || normalizedStatus === BadgeProgressStatus.Draft;
  }

  getExistingBadgeStatusLabel(badgeId: string): string | null {
    const existing = this.badgeProgresses().find(item => item.badgeId === badgeId);
    if (!existing) {
      return null;
    }

    const normalizedStatus = normalizeBadgeProgressStatus(existing.status);
    return getBadgeProgressStatusLabel(normalizedStatus);
  }

  getSubmitBadgeButtonLabel(badgeId: string): string {
    if (this.submittingBadgeId() === badgeId) {
      return 'Додаємо...';
    }

    const existing = this.badgeProgresses().find(item => item.badgeId === badgeId);
    if (!existing) {
      return 'Додати';
    }

    const normalizedStatus = normalizeBadgeProgressStatus(existing.status);
    if (normalizedStatus === BadgeProgressStatus.Rejected) {
      return 'Подати знову';
    }

    return 'Додати';
  }

  openBadgeDetails(badgeId: string): void {
    this.badgeDetailsId.set(badgeId);
    this.isBadgeDetailsVisible.set(true);
  }

  getCatalogBadgeImageUrl(imagePath: string): string | null {
    return this.badgeImageBlobService.resolveBadgeImageForDisplay(resolveBadgeImageUrl(imagePath));
  }

  getSkillBadgeImageUrl(imageUrl: string | null): string | null {
    return this.badgeImageBlobService.resolveBadgeImageForDisplay(imageUrl);
  }

  getProbeStatusLabel(status: ProbeProgressStatus): string {
    return getProbeProgressStatusLabel(status);
  }

  getProbeSummaryMeta(row: MemberProbeRowView): string {
    if (row.lockedBehindTitle) {
      return `Відкриється після закриття: ${row.lockedBehindTitle}`;
    }

    if (row.hasNoPoints) {
      return 'Складається з проєктів: опис і фото на сторінці проби';
    }

    if (row.completedAtUtc) {
      return `Завершено: ${this.formatDate(row.completedAtUtc)}`;
    }

    const statusLabel = this.getProbeStatusLabel(row.status);
    if (row.pointsCount === null) {
      return statusLabel;
    }

    return `${statusLabel} · ${row.pointsCount} точок`;
  }

  openProbeDetails(row: MemberProbeRowView): void {
    if (!this.memberKey() || row.isDisabled || !row.canOpenDetails) {
      return;
    }

    this.router.navigate(['/member', this.memberKey(), 'probe', row.probeId]);
  }

  submitBadge(badgeId: string): void {
    const memberKey = this.memberKey();
    if (!memberKey || this.isSubmittingSkill() || !this.canSubmitBadge(badgeId)) {
      return;
    }

    this.isSubmittingSkill.set(true);
    this.submittingBadgeId.set(badgeId);
    this.addSkillErrorMessage.set(null);
    this.addSkillSuccessMessage.set(null);

    this.memberProgressService
      .submitBadgeProgress(memberKey, badgeId, { note: null })
      .subscribe({
        next: () => {
          this.isSubmittingSkill.set(false);
          this.submittingBadgeId.set(null);
          this.isAddSkillDialogVisible.set(false);
          this.addSkillSuccessMessage.set('Вмілість успішно подана на підтвердження.');
          this.loadSkills(memberKey!);
        },
        error: (error) => {
          console.error('Error submitting badge:', error);
          this.isSubmittingSkill.set(false);
          this.submittingBadgeId.set(null);
          this.addSkillErrorMessage.set(failureDetail(error, 'Не вдалося подати вмілість. Спробуй ще раз.'));
        }
      });
  }

  isInlineModerationInProgress(badgeId: string): boolean {
    return this.inlineModerationBadgeId() === badgeId;
  }

  approvePendingSkill(skill: MemberSkillItemView): void {
    this.inlineModerateSkill(skill, true);
  }

  removeConfirmedSkill(skill: MemberSkillItemView): void {
    this.inlineModerateSkill(skill, false);
  }

  openSkillsReviewFromDialog(): void {
    const kurinKey = this.member()?.kurinKey || this.authService.getAuthStateValue()?.kurinKey;
    if (!kurinKey || !this.canOpenSkillsReview) {
      return;
    }

    this.isAllSkillsDialogVisible.set(false);
    this.router.navigate(['/kurin', kurinKey, 'review', 'skills']);
  }

  private inlineModerateSkill(skill: MemberSkillItemView, isApproved: boolean): void {
    if (!this.memberKey() || !this.canInlineModerateSkills || this.isInlineModerationBusy) {
      return;
    }

    if (isApproved) {
      this.executeInlineModeration(skill, true);
      return;
    }

    this.confirmationService.confirm({
      header: 'Видалити підтверджену вмілість?',
      message: `Видалити підтверджену вмілість "${skill.title}"?`,
      icon: 'pi pi-trash',
      rejectLabel: 'Скасувати',
      rejectButtonProps: {
        label: 'Скасувати',
        severity: 'secondary',
        outlined: true
      },
      acceptButtonProps: {
        label: 'Видалити',
        severity: 'danger'
      },
      accept: () => {
        this.executeInlineModeration(skill, false);
      }
    });
  }

  private executeInlineModeration(skill: MemberSkillItemView, isApproved: boolean): void {
    const memberKey = this.memberKey();
    if (!memberKey || this.isInlineModerationBusy) {
      return;
    }

    this.inlineModerationBadgeId.set(skill.badgeId);
    this.inlineModerationMessage.set(null);

    this.memberProgressService
      .reviewBadgeProgress(memberKey, skill.badgeId, { isApproved, note: null })
      .pipe(finalize(() => {
        this.inlineModerationBadgeId.set(null);
      }))
      .subscribe({
        next: () => {
          this.inlineModerationSeverity.set('success');
          this.inlineModerationMessage.set(isApproved
            ? `Вмілість "${skill.title}" підтверджено.`
            : `Вмілість "${skill.title}" видалено з підтверджених.`);
          this.loadSkills(memberKey!);
        },
        error: (error) => {
          if (error?.status === 409) {
            this.inlineModerationSeverity.set('warn');
            this.inlineModerationMessage.set('Стан вмілості вже змінено в іншому запиті. Дані оновлено.');
            this.loadSkills(memberKey!);
            return;
          }

          if (error?.status === 403) {
            this.inlineModerationSeverity.set('error');
            this.inlineModerationMessage.set(failureDetail(error, 'Немає доступу для цієї дії модерації.'));
            return;
          }

          this.inlineModerationSeverity.set('error');
          this.inlineModerationMessage.set(failureDetail(error, 'Не вдалося виконати дію. Спробуй ще раз.'));
        }
      });
  }

  private loadSkills(memberKey: string): void {
    this.isSkillsLoading.set(true);
    this.skillsLoadFailed.set(false);

    let hasLoadError = false;

    forkJoin({
      badges: this.badgesCatalogService.getAll(1000).pipe(
        catchError((error) => {
          console.error('Error fetching badges catalog:', error);
          hasLoadError = true;
          return of([] as BadgeCatalogItemDto[]);
        })
      ),
      offered: (isUsableKey(this.member()?.kurinKey) ? this.badgesCatalogService.getForKurin(this.member()!.kurinKey!) : of([] as BadgeCatalogItemDto[])).pipe(
        catchError((error) => {
          console.error('Error fetching the kurin badges:', error);
          hasLoadError = true;
          return of([] as BadgeCatalogItemDto[]);
        })
      ),
      progresses: this.memberProgressService.getBadgeProgresses(memberKey).pipe(
        catchError((error) => {
          console.error('Error fetching badge progresses:', error);
          hasLoadError = true;
          return of([] as BadgeProgressDto[]);
        })
      )
    }).subscribe(({ badges, offered, progresses }) => {
      this.allBadgesCatalog.set(badges);
      this.offeredBadges.set(offered);
      this.badgeProgresses.set(progresses);
      this.skillsSummary.set(buildMemberSkillsSummary(progresses, badges));
      this.skillsLoadFailed.set(hasLoadError);
      this.isSkillsLoading.set(false);
    });
  }

  private loadProbes(memberKey: string): void {
    this.isProbesLoading.set(true);
    this.probesLoadFailed.set(false);

    let hasLoadError = false;

    // The server lays out the line (the гурток's edition, or the one a closed probe holds them to).
    // An API or a recorded demo without that route gets the catalogue and the fallback line instead.
    const line$ = this.memberProgressService.getProbeLine(memberKey).pipe(
      map(probes => ({ probes, laidOut: true })),
      catchError(() => this.probesCatalogService.getAll().pipe(
        map(probes => ({ probes, laidOut: false })),
        catchError((error) => {
          console.error('Error fetching probes catalog:', error);
          hasLoadError = true;
          return of({ probes: [] as ProbeSummaryDto[], laidOut: true });
        })
      ))
    );

    line$
      .pipe(
        switchMap(({ probes, laidOut }) => {
          if (probes.length === 0) {
            return of({ probes, laidOut, progresses: [] as ProbeProgressDto[] });
          }

          return forkJoin(
            probes.map(probe =>
              this.memberProgressService.getProbeProgress(memberKey, probe.id).pipe(
                catchError((error) => {
                  console.error(`Error fetching probe progress for ${probe.id}:`, error);
                  hasLoadError = true;
                  return of(null);
                })
              )
            )
          ).pipe(
            map(progresses => ({
              probes,
              laidOut,
              progresses: progresses.filter((progress): progress is ProbeProgressDto => progress !== null)
            }))
          );
        })
      )
      .subscribe(({ probes, laidOut, progresses }) => {
        const line = laidOut ? probes : probeLine(probes, startedProbeIds(progresses));
        this.probeRows.set(buildMemberProbeRows(line, progresses));
        this.probesLoadFailed.set(hasLoadError);
        this.isProbesLoading.set(false);
      });
  }

  private createEmptySkillsSummary(): MemberSkillsSummaryView {
    return {
      recentConfirmed: [],
      pendingConfirmation: [],
      orderedPreview: []
    };
  }

  private formatDate(value: string): string {
    return formatUtcDateTime(value, { year: 'numeric', month: '2-digit', day: '2-digit' }) ?? value;
  }

  onEditMember() {
    const editRoute = this.resolveEditRoute();
    if (!editRoute) {
      console.error('Cannot edit member without a group or kurin scope:', this.memberKey());
      return;
    }

    this.router.navigate(editRoute, { state: { fromMember: true } });
  }

  // A member with no group is edited in the kurin scope — the group route would carry
  // Guid.Empty as its :groupKey and lead the user into a dead page.
  private resolveEditRoute(): unknown[] | null {
    if (isUsableKey(this.member()?.groupKey)) {
      return ['/group', this.member()?.groupKey, 'member', 'upsert', this.memberKey()];
    }

    if (isUsableKey(this.member()?.kurinKey)) {
      return ['/kurin', this.member()?.kurinKey, 'member', 'upsert', this.memberKey()];
    }

    return null;
  }

  onSaveAward(request: UpsertMemberAwardRequest): void {
    const memberKey = this.memberKey();
    if (!memberKey) return;
    this.memberAwardService.upsertAward(memberKey, request).subscribe({
      next: () => {
        this.refreshData();
      },
      error: (error: unknown) => {
        this.messageService.add({ severity: 'error', summary: 'Не вдалося зберегти відзначення', detail: failureDetail(error, 'Спробуй ще раз.') });
      }
    });
  }

  /** The person pins or unpins a відзначення of their own; the card reads the order again. */
  onPinAward(block: AwardBlock): void {
    this.memberAwardService.pinAward({ ...block.pin, pinned: !block.pinned }).subscribe({
      next: () => this.refreshData(),
      error: (error) => console.error('Error pinning award:', error)
    });
  }

  onDeleteAward(awardKey: string): void {
    const memberKey = this.memberKey();
    if (!memberKey) return;
    this.memberAwardService.deleteAward(memberKey, awardKey).subscribe({
      next: () => {
        this.refreshData();
      },
      error: (error) => {
        console.error('Error deleting award:', error);
      }
    });
  }

  onReviewAward(request: { awardKey: string, isApproved: boolean }): void {
    const memberKey = this.memberKey();
    if (!memberKey) return;
    this.memberAwardService.reviewAward(memberKey, request.awardKey, { isApproved: request.isApproved, note: null }).subscribe({
      next: () => {
        this.refreshData();
      },
      error: (error) => {
        console.error('Error reviewing award:', error);
      }
    });
  }
}
