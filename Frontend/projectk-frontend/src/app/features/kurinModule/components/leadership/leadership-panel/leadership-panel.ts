import { DatePipe } from '@angular/common';
import { Component, OnChanges, inject, ChangeDetectionStrategy, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputIconModule } from '@openng/optimus-ui/inputicon';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { TableModule } from '@openng/optimus-ui/table';
import { TagModule } from '@openng/optimus-ui/tag';
import { ToggleSwitchModule } from '@openng/optimus-ui/toggleswitch';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { PermissionService } from '../../../../authModule/services/permission-service/permission.service';
import { LeadershipDto, LeadershipHistoryDto } from '../../../models/requests/leadership/leadership.dto';
import { LeadershipService } from '../../../services/leadership-service/leadership.service';
import { MemberLookupDto } from '../../../models/requests/member/member-lookup.dto';
import { compareLeadershipHistoriesByDefault } from '../../../functions/leadership-role-order.function';
import { EmptyStateComponent } from '../../../../../shared/empty-state/empty-state';
import { leadershipRoleSeverity, leadershipRoleDisplayName, memberDisplayName } from '../../../functions/leadership-role-display.function';

@Component({
  selector: 'app-leadership-panel',
  imports: [
    FormsModule,
    ButtonModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    TableModule,
    TagModule,
    ToggleSwitchModule,
    TooltipModule,
    EmptyStateComponent,
    DatePipe
],
  templateUrl: './leadership-panel.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './leadership-panel.css'
})
export class LeadershipPanelComponent implements OnChanges {
  readonly archiveScrollHeight = '27.5rem';

  readonly leadershipType = input<'kurin' | 'group'>('group');
  readonly typeKey = input('');

  private readonly leadershipService = inject(LeadershipService);
  private readonly permissionService = inject(PermissionService);
  private readonly router = inject(Router);

  readonly leadership = signal<LeadershipDto | null>(null);
  readonly histories = signal<LeadershipHistoryDto[]>([]);
  readonly showArchived = signal(false);
  searchTerm = '';
  readonly isLoading = signal(false);

  ngOnChanges(): void {
    if (this.typeKey()) {
      this.loadLeadership();
    }
  }

  get canSetupLeadership(): boolean {
    return this.permissionService.canSetupLeadership(this.leadershipType());
  }

  get title(): string {
    return this.leadershipType() === 'kurin' ? 'Провід куреня' : 'Провід гуртка';
  }

  get visibleHistories(): LeadershipHistoryDto[] {
    const search = this.searchTerm.trim().toLowerCase();
    return this.histories()
      .filter(history => this.showArchived() || !history.endDate)
      .filter(history => {
        if (!search) {
          return true;
        }

        const name = memberDisplayName(history.member).toLowerCase();
        const role = leadershipRoleDisplayName(history.role, undefined, !!history.member?.isPlastunka).toLowerCase();
        return name.includes(search) || role.includes(search);
      })
      .sort(compareLeadershipHistoriesByDefault);
  }

  loadLeadership(): void {
    this.isLoading.set(true);
    this.leadershipService.getLeadershipByTypeAndKey(this.leadershipType(), this.typeKey()).subscribe({
      next: (leadership) => {
        this.leadership.set(leadership);
        this.histories.set(leadership?.leadershipHistories ?? []);
        this.isLoading.set(false);
      },
      error: () => {
        this.leadership.set(null);
        this.histories.set([]);
        this.isLoading.set(false);
      }
    });
  }

  onSettingsSelect(): void {
    const leadership = this.leadership();
    if (leadership) {
      this.router.navigate(['/leadership', leadership.leadershipKey, this.leadershipType(), this.typeKey()]);
      return;
    }

    this.router.navigate(['/leadership/create', this.leadershipType(), this.typeKey()]);
  }

  onMemberSelect(member: MemberLookupDto): void {
    if (member?.memberKey) {
      this.router.navigate(['/member', member.memberKey]);
    }
  }

  /** Template adapters — the rules live in leadershipRoleDisplay.function.ts. */
  getRoleSeverity(history: LeadershipHistoryDto) {
    return leadershipRoleSeverity(history);
  }

  getRoleDisplayName(role: string, female?: boolean | null): string {
    return leadershipRoleDisplayName(role, undefined, !!female);
  }

  getMemberName(member: MemberLookupDto): string {
    return memberDisplayName(member);
  }
}
