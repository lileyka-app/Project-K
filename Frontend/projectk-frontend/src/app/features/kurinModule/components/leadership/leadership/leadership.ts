import { Component, inject, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { LeadershipDto, LeadershipHistoryDto } from '../../../models/requests/leadership/leadership.dto';
import { MemberLookupDto } from '../../../models/requests/member/member-lookup.dto';
import { MemberDto } from '../../../models/member.dto';
import { ActivatedRoute, Router } from '@angular/router';
import { LeadershipService } from '../../../services/leadership-service/leadership.service';
import { MemberService } from '../../../services/member-service/member.service';
import { FormArray, FormBuilder, FormGroup, ReactiveFormsModule, Validators, FormsModule } from '@angular/forms';
import { map } from 'rxjs/operators';

import { TableModule } from '@openng/optimus-ui/table';

import { ButtonModule } from "@openng/optimus-ui/button";
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { ProgressSpinnerModule } from '@openng/optimus-ui/progressspinner';
import { SelectModule } from '@openng/optimus-ui/select';
import { ToggleSwitchModule } from '@openng/optimus-ui/toggleswitch';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputIconModule } from '@openng/optimus-ui/inputicon';

import { LeadershipRole } from '../../../models/enums/leadership-role.enum';
import { toDateOnlyString } from '../../../functions/to-date-only-string.function';
import { compareLeadershipHistoriesByDefault } from '../../../functions/leadership-role-order.function';
import { leadershipRoleDisplayName } from '../../../functions/leadership-role-display.function';

const COMMON_ROLES: LeadershipRole[] = [
  LeadershipRole.Suddya,
  LeadershipRole.Pysar,
  LeadershipRole.Skarbnyk,
  LeadershipRole.Horunjiy,
  LeadershipRole.Gospodar,
  LeadershipRole.Hronikar
];
const MULTI_MEMBER_ROLES = new Set<LeadershipRole>([LeadershipRole.Vykhovnyk, LeadershipRole.Instruktor]);

export const LEADERSHIP_ROLE_MAP: Record<string, LeadershipRole[]> = {
  kurin: [ LeadershipRole.Kurinnuy, ...COMMON_ROLES, LeadershipRole.OtherKurin ],
  group: [ LeadershipRole.Hurtkoviy, ...COMMON_ROLES, LeadershipRole.OtherGroup ]
};

type LeadershipType = 'kurin' | 'group';

@Component({
  selector: 'app-leadership-component',
  imports: [
    ReactiveFormsModule,
    FormsModule,
    DatePipe,
    TableModule,
    ButtonModule,
    SelectModule,
    InputTextModule,
    TooltipModule,
    ProgressSpinnerModule,
    ToggleSwitchModule,
    IconFieldModule,
    InputIconModule
],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './leadership.html',
})
export class LeadershipComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly leadershipService = inject(LeadershipService);
  private readonly memberService = inject(MemberService);
  private readonly fb = inject(FormBuilder);

  leadershipForm: FormGroup;
  readonly leadershipKey = signal<string | null>(null);
  readonly leadershipType = signal<LeadershipType | null>(null);
  readonly entityKey = signal<string | null>(null);
  readonly isLoading = signal(false);
  
  readonly allMembers = signal<MemberLookupDto[]>([]);
  
  readonly showArchived = signal(false);
  readonly searchTerm = signal('');

  constructor() {
    this.leadershipForm = this.fb.group({
      leadershipHistories: this.fb.array([])
    });
  }

  ngOnInit(): void {
    this.isLoading.set(true);
    this.route.paramMap.subscribe(params => {
      this.leadershipKey.set(params.get('leadershipKey'));
      const rawType = params.get('type');
      this.leadershipType.set(rawType ? rawType.toLowerCase() as LeadershipType : null);
      this.entityKey.set(params.get('entityKey'));

      const leadershipKey = this.leadershipKey();
      const leadershipType = this.leadershipType();
      if (leadershipKey) {
        this.loadData(leadershipKey);
      } else if (leadershipType && this.entityKey()) {
        this.loadAllMembers(); 
        this.buildFormRowsFromDefaults(leadershipType);
        this.isLoading.set(false);
      }
    });
  }

  loadData(key: string): void {
    this.leadershipService.getLeadershipByKey(key).subscribe({
      next: (leadership) => {
        this.leadershipType.set(leadership.type!.toLowerCase() as LeadershipType);
        this.entityKey.set(leadership.entityKey!);
        this.loadAllMembers(); 
        this.patchForm(leadership);
        this.isLoading.set(false);
      },
      error: (err) => console.error(err)
    });
  }

  loadAllMembers(): void {
    const leadershipType = this.leadershipType();
    if (!leadershipType) return;
    let groupKey: string | undefined = undefined;
    let kurinKey: string | undefined = undefined;
    const type = leadershipType.toLowerCase();

    if (type === 'group') groupKey = this.entityKey() ?? undefined;
    else if (type === 'kurin') kurinKey = this.entityKey() ?? undefined;

    this.memberService.getAll(groupKey, kurinKey).pipe(
      map((fullMembers: MemberDto[]) => 
        fullMembers.map(member => ({
          memberKey: member.memberKey,
          firstName: member.firstName,
          middleName: member.middleName ?? null,
          lastName: member.lastName
        }))
      )
    ).subscribe({
      next: (lookupMembers) => this.allMembers.set(lookupMembers),
      error: (err) => console.error(err)
    });
  }
  
  patchForm(data: LeadershipDto): void {
    this.leadershipHistories.clear();

    const typeKey = this.leadershipType()?.toLowerCase() || '';
    const rolesForType = LEADERSHIP_ROLE_MAP[typeKey] || [];
    const rolesFromData = new Map<LeadershipRole, LeadershipHistoryDto[]>();

    data.leadershipHistories.forEach(history => {
      const role = history.role as LeadershipRole;
      if (!rolesFromData.has(role)) rolesFromData.set(role, []);
      rolesFromData.get(role)!.push(history);
    });

    rolesForType.forEach(role => {
      const histories = rolesFromData.get(role) || [];
      
      histories.sort(compareLeadershipHistoriesByDefault);

      histories.forEach(h => {
        this.leadershipHistories.push(this.createHistoryRow(role, h));
      });

      const hasActiveMember = histories.some(h => !h.endDate);
      if (!hasActiveMember) {
        this.leadershipHistories.push(this.createHistoryRow(role));
      }
    });
  }

  buildFormRowsFromDefaults(type: LeadershipType): void {
    const roles = LEADERSHIP_ROLE_MAP[type] || [];
    roles.forEach(role => {
      this.leadershipHistories.push(this.createHistoryRow(role));
    });
  }

  get leadershipHistories(): FormArray {
    return this.leadershipForm.get('leadershipHistories') as FormArray;
  }

  private createHistoryRow(role: LeadershipRole, data: LeadershipHistoryDto | null = null): FormGroup {
    const isArchived = !!data?.endDate;
    return this.fb.group({
      role: [{ value: role, disabled: true }, Validators.required],
      // Жодна роль не обов'язкова: у проводі буває лише курінний чи гуртковий, суддя й писар, а
      // решти людей просто немає. Порожній рядок означає «роль нікому не призначено».
      member: [{ value: data?.member || null, disabled: isArchived }],
      startDate: [data?.startDate ? new Date(data.startDate) : null],
      endDate: [data?.endDate ? new Date(data.endDate) : null],
      leadershipHistoryKey: [data?.leadershipHistoryKey || null],
      leadershipKey: [data?.leadershipKey || this.leadershipKey() || null]
    });
  }

  isRowVisible(index: number): boolean {
    const control = this.leadershipHistories.at(index);
    const val = control.getRawValue();
    const isArchived = !!val.endDate;

    if (!this.showArchived() && isArchived) {
        return false;
    }

    if (this.searchTerm()) {
        const term = this.searchTerm().toLowerCase();
        const roleName = leadershipRoleDisplayName(val.role, undefined, !!val.member?.isPlastunka).toLowerCase();
        const memberName = val.member 
            ? `${val.member.lastName} ${val.member.firstName}`.toLowerCase() 
            : '';
        
        if (!roleName.includes(term) && !memberName.includes(term)) {
            return false;
        }
    }

    return true;
  }

  onRemoveRow(index: number): void {
    const control = this.leadershipHistories.at(index);
    const role = control.getRawValue().role as LeadershipRole;

    this.leadershipHistories.removeAt(index);

    // Роль на одну людину лишається в списку порожнім рядком, щоб її можна було призначити пізніше
    if (!this.canHaveMultipleMembers(role)) {
       const remainingRows = this.getRoleRowsCount(role);
       if (remainingRows === 0) {
           this.addRoleRow(role);
       }
    }
  }

  /**
   * Новий провід без жодної людини зберігати нема чого. Наявний — можна: зняти всіх означає
   * закрити їхні ролі.
   */
  get canSave(): boolean {
    return !!this.leadershipKey()
      || this.leadershipHistories.getRawValue().some((h: LeadershipHistoryDto) => h.member && !h.endDate);
  }

  saveCadence(): void {
    if (this.leadershipForm.invalid || !this.canSave) {
      this.leadershipForm.markAllAsTouched();
      return;
    }
    this.isLoading.set(true);
    const formOutput = this.leadershipForm.getRawValue();

    const payload: LeadershipDto = {
      leadershipKey: this.leadershipKey(),
      type: (this.leadershipType()![0].toUpperCase() + this.leadershipType()?.slice(1)) as 'kurin' | 'group',
      entityKey: this.entityKey()!,
      startDate: toDateOnlyString(new Date())!,
      endDate: null,
      
      // Відправляємо тільки заповнені рядки. Бекенд видалить ті, що ми прибрали.
      leadershipHistories: formOutput.leadershipHistories
        .filter((h: LeadershipHistoryDto) => h.member !== null && !h.endDate) 
        .map((h: LeadershipHistoryDto) => ({
          ...h,
          startDate: h.startDate ? toDateOnlyString(h.startDate) : toDateOnlyString(new Date())!,
          endDate: null,
          member: {
            memberKey: h.member.memberKey,
            firstName: h.member.firstName,
            lastName: h.member.lastName,
            middleName: h.member.middleName ?? null
          }
        }))
    };

    const leadershipKey = this.leadershipKey();
    const saveOperation = leadershipKey
      ? this.leadershipService.update(leadershipKey, payload)
      : this.leadershipService.create(payload);

    saveOperation.subscribe({
      next: (response) => {
        this.isLoading.set(false);
        this.patchForm(response);
        const type = this.leadershipType()?.toLowerCase();
        if (type == 'kurin') this.router.navigate(['/kurin']);
        else if (type == 'group') this.router.navigate(['/group', this.entityKey()]);
      },
      error: (err) => {
        console.error(err);
        this.isLoading.set(false);
      }
    });
  }

  canHaveMultipleMembers(role: LeadershipRole): boolean {
    return MULTI_MEMBER_ROLES.has(role);
  }

  addRoleRow(role: LeadershipRole): void {
    this.leadershipHistories.push(this.createHistoryRow(role));
  }

  getRoleRowsCount(role: LeadershipRole): number {
    return this.leadershipHistories.controls.filter(
      control => control.getRawValue().role === role
    ).length;
  }

  /** Template adapter — the map lives in leadershipRoleDisplay.function.ts. */
  public getRoleDisplayName(role: LeadershipRole, female?: boolean | null): string {
    return leadershipRoleDisplayName(role, undefined, !!female);
  }
}
