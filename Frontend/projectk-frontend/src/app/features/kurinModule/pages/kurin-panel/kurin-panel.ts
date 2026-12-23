import { Component, ElementRef, inject, OnInit, ChangeDetectionStrategy, viewChild, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { TableModule } from '@openng/optimus-ui/table';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { GroupService } from '../../services/group-service/group.service';
import { GroupDto } from '../../models/group.dto';
import { SplitButton } from '@openng/optimus-ui/splitbutton';
import { ManageAction, ManagePanelComponent, ManagePanelConfig } from '../../components/manage-panel/manage-panel';
import { MenuItem } from '@openng/optimus-ui/api';
import { MenuModule } from '@openng/optimus-ui/menu';
import { TagModule } from '@openng/optimus-ui/tag';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { KurinService } from '../../services/kurin-service/kurin.service';
import { KurinMarkComponent } from '../../components/kurin-mark/kurin-mark';
import { ImageCropDialogComponent } from '../../components/image-crop-dialog/image-crop-dialog';
import { MessageService } from '@openng/optimus-ui/api';
import { MAX_IMAGE_BYTES, isImageTooLarge } from '../../../../shared/functions/image-upload.function';
import { AuthService } from '../../../authModule/services/auth-service/auth.service';
import { PermissionService } from '../../../authModule/services/permission-service/permission.service';
import { MemberListComponent } from '../../components/member-list/member-list';
import { KurinDto } from '../../models/kurin.dto';
import { KurinBranch, isSeniorBranch } from '../../models/enums/kurin-branch.enum';
import { kurinBranchTags, kurinBranchesName } from '../../../../shared/functions/kurin-label.function';
import { KvPanelComponent } from '../../components/kv-panel/kv-panel';
import { LeadershipPanelComponent } from '../../components/leadership/leadership-panel/leadership-panel';
import { MenuItemsCache } from '../../functions/menu-items-cache';
import { EmptyStateComponent } from '../../../../shared/empty-state/empty-state';
import { MenuEndDirective } from '../../../../shared/menu-end/menu-end.directive';

@Component({
  selector: 'app-kurin-panel',
  imports: [
    MenuEndDirective,
    ReactiveFormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    TextareaModule,
    SplitButton,
    MenuModule,
    ManagePanelComponent,
    KurinMarkComponent,
    MemberListComponent,
    TagModule,
    TooltipModule,
    KvPanelComponent,
    LeadershipPanelComponent,
    EmptyStateComponent,
    ImageCropDialogComponent
  ],
  templateUrl: './kurin-panel.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './kurin-panel.css'
})
export class KurinPanelComponent implements OnInit {
  private readonly route: ActivatedRoute = inject(ActivatedRoute);
  private readonly router: Router = inject(Router);
  private readonly groupService = inject(GroupService);
  private readonly kurinService = inject(KurinService);
  private readonly messageService = inject(MessageService);
  private readonly emblemInput = viewChild<ElementRef<HTMLInputElement>>('emblemInput');
  readonly emblemSaving = signal(false);
  /** Картинка, яку обрізають перед завантаженням емблеми. */
  readonly emblemFile = signal<File | undefined>(undefined);
  readonly emblemDialogVisible = signal(false);
  private readonly authService = inject(AuthService);
  private readonly permissionService = inject(PermissionService);
  private readonly fb = inject(FormBuilder);

  readonly groups = signal<GroupDto[]>([]);
  readonly actions = signal<MenuItem[]>([]);

  readonly kurinKey = signal('');
  readonly kurinNumber = signal<number | null>(null);
  readonly kurinData = signal<KurinDto | null>(null);

  readonly canManageGroups = signal(false);
  readonly canManageMembers = signal(false);
  readonly canEditKurinProfile = signal(false);
  readonly profileEditMode = signal(false);
  readonly profileSaving = signal(false);
  readonly reportDownloading = signal(false);
  readonly descriptionExpanded = signal(false);

  readonly descriptionCollapseLimit = 360;
  private readonly kurinEditMenuCache = new MenuItemsCache();

  profileForm: FormGroup = this.fb.group({
    stanytsia: ['', Validators.maxLength(120)],
    regionOrCountry: ['', Validators.maxLength(120)],
    namedAfter: ['', Validators.maxLength(200)],
    description: ['', Validators.maxLength(4000)]
  });

  groupPanelConfig: ManagePanelConfig = {
    entityType: 'group',
    title: 'Гурток',
    deleteAction: { verb: 'Розформувати', question: 'Розформувати гурток', note: 'Гурток і його провід лишаться в архіві куреня.' },
    fields: [
      {
        name: 'groupKey',
        label: 'Системний ключ',
        type: 'text',
        required: true,
        hiddenOn: ['create', 'delete'],
        disabledOn: ['update']
      },
      {
        name: 'kurinKey',
        label: 'Курінь',
        type: 'text',
        required: true,
        hiddenOn: ['create', 'delete', 'update'],
        disabledOn: ['update']
      },
      {
        name: 'name',
        label: 'Назва гуртка',
        type: 'text',
        placeholder: 'Наприклад: Сіроманці',
        required: true,
        hiddenOn: ['delete']
      }
    ],
    displayName: (entity: GroupDto) => entity.name,
    createFactory: () => ({ groupKey: '', name: '', kurinKey: this.kurinKey() })
  };

  readonly groupPanelVisible = signal(false);
  readonly groupPanelParameter = signal<ManageAction | 'undef'>('undef');
  readonly selectedGroup = signal<GroupDto | null>(null);

  get descriptionText(): string {
    return this.kurinData()?.description?.trim() ?? '';
  }

  /** Гілка куреня. Курені, заведені до появи поділу, — УПЮ, і це не заглушка, а те, чим вони є. */
  onEmblemPicked(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file || !this.kurinKey()) return;
    if (isImageTooLarge(file)) {
      this.messageService.add({ severity: 'error', summary: 'Не завантажено', detail: `Емблема більша за ${MAX_IMAGE_BYTES / 1024 / 1024} МБ. Обери менший файл.` });
      return;
    }
    this.emblemFile.set(file);
    this.emblemDialogVisible.set(true);
  }

  /** Обрізана емблема йде як PNG: прозоре тло щита лишається прозорим. */
  uploadCroppedEmblem(blob: Blob | null): void {
    if (!blob || !this.kurinKey() || this.emblemSaving()) return;
    const name = (this.emblemFile()?.name ?? 'emblem').replace(/\.[^.]+$/, '') || 'emblem';
    const file = new File([blob], `${name}.png`, { type: 'image/png' });
    if (isImageTooLarge(file)) {
      this.messageService.add({ severity: 'error', summary: 'Не завантажено', detail: `Емблема більша за ${MAX_IMAGE_BYTES / 1024 / 1024} МБ. Обери меншу область.` });
      return;
    }
    this.emblemSaving.set(true);
    this.kurinService.uploadEmblem(this.kurinKey(), file).subscribe({
      next: kurin => {
        this.emblemDialogVisible.set(false);
        this.emblemFile.set(undefined);
        this.emblemSaved(kurin, 'Емблему збережено');
      },
      error: () => {
        this.emblemSaving.set(false);
        this.messageService.add({ severity: 'error', summary: 'Не завантажено', detail: 'Емблему не збережено. Спробуй ще раз.' });
      }
    });
  }

  cancelEmblemCrop(): void {
    if (this.emblemSaving()) return;
    this.emblemDialogVisible.set(false);
    this.emblemFile.set(undefined);
  }

  private removeEmblem(): void {
    if (!this.kurinKey()) return;
    this.emblemSaving.set(true);
    this.kurinService.deleteEmblem(this.kurinKey()).subscribe({
      next: kurin => this.emblemSaved(kurin, 'Емблему прибрано'),
      error: () => { this.emblemSaving.set(false); }
    });
  }

  private emblemSaved(kurin: KurinDto, summary: string): void {
    this.emblemSaving.set(false);
    this.kurinData.set(kurin);
    this.messageService.add({ severity: 'success', summary });
  }

  get branchLabel(): string {
    return kurinBranchTags(this.kurinData()?.branches, this.kurinData()?.branch ?? KurinBranch.UPYu);
  }

  /** Старший курінь (УСП, УПС чи обидві) — називається числами в гілках, а не одним числом. */
  get isSenior(): boolean {
    return isSeniorBranch(this.kurinData()?.branch);
  }

  /** «5-й курінь УСП · 20-й курінь УПС». */
  get seniorTitle(): string {
    return kurinBranchesName(this.kurinData()?.branches);
  }

  get isDescriptionLong(): boolean {
    return this.descriptionText.length > this.descriptionCollapseLimit;
  }

  get hasKurinEditActions(): boolean {
    return this.canEditKurinProfile();
  }

  /** One thing to edit opens at once; a senior kurin's emblem makes it a menu. */
  onKurinEditClick(event: Event, menu: { toggle: (event: Event) => void }): void {
    const items = this.kurinEditMenuItems;
    if (items.length === 1) {
      items[0].command?.({ originalEvent: event, item: items[0] });
      return;
    }
    menu.toggle(event);
  }

  get kurinEditMenuItems(): MenuItem[] {
    return this.kurinEditMenuCache.get(
      [
        this.canEditKurinProfile(),
        this.canManageGroups(),
        this.isSenior,
        this.kurinData()?.emblemUrl ?? null,
        this.emblemSaving(),
        this.reportDownloading(),
        this.kurinKey()
      ],
      () => this.buildKurinEditMenuItems());
  }

  private buildKurinEditMenuItems(): MenuItem[] {
    const items: MenuItem[] = [];

    if (this.canEditKurinProfile()) {
      items.push({
        label: 'Дані куреня',
        icon: 'pi pi-pencil',
        command: () => this.startProfileEdit()
      });
    }

    // A senior kurin shows its emblem where УПЮ shows the number plate; it puts it there itself.
    if (this.canEditKurinProfile() && this.isSenior) {
      items.push({
        label: this.kurinData()?.emblemUrl ? 'Замінити емблему' : 'Завантажити емблему',
        icon: 'pi pi-image',
        disabled: this.emblemSaving(),
        command: () => this.emblemInput()?.nativeElement.click()
      });
      if (this.kurinData()?.emblemUrl) {
        items.push({
          label: 'Прибрати емблему',
          icon: 'pi pi-trash',
          disabled: this.emblemSaving(),
          command: () => this.removeEmblem()
        });
      }
    }

    return items;
  }

  ngOnInit() {
    this.authService.getAuthState().subscribe(state => {
      if (state?.kurinKey) {
        this.kurinKey.set(state.kurinKey);
        this.canManageGroups.set(this.permissionService.canManageGroups());
        this.canManageMembers.set(this.permissionService.canManageGroups());
        this.canEditKurinProfile.set(this.permissionService.canManageGroups());
        this.refreshData();
      }
    });
  }

  refreshData() {
    if (!this.kurinKey()) return;

    this.groupService.getAllByKurinKey(this.kurinKey()).subscribe({
      next: (groups) => {
        this.groups.set(groups);
      },
      error: (error) => {
        console.error('Error fetching groups:', error);
      }
    });

    this.kurinService.getByKey(this.kurinKey()).subscribe({
      next: (kurin) => {
        this.kurinNumber.set(kurin.number);
        this.kurinData.set(kurin);
        this.descriptionExpanded.set(false);
        this.patchProfileForm(kurin);
      },
      error: (error) => {
        console.error('Error fetching kurin:', error);
      }
    });
  }

  prepareItemActions(item: GroupDto): void {
    this.actions.set([
      {
        label: 'Редагувати',
        icon: 'pi pi-pencil',
        command: () => { this.onGroupActionClick(item, 'update'); }
      },
      {
        label: 'Розформувати',
        icon: 'pi pi-inbox',
        command: () => { this.onGroupActionClick(item, 'delete'); }
      }
    ]);
  }

  onGroupActionClick(item: GroupDto | null, action: ManageAction) {
    this.groupPanelParameter.set(action);
    this.selectedGroup.set(action === 'create' ? null : item);
    this.groupPanelVisible.set(true);
  }

  onGroupManage(e: { action: ManageAction; entity: GroupDto }) {
    switch (e.action) {
      case 'create': this.groupService.create(e.entity).subscribe(() => this.refreshData()); break;
      case 'update': this.groupService.update(e.entity.groupKey, e.entity).subscribe(() => this.refreshData()); break;
      case 'delete':
        this.groupService.delete(e.entity.groupKey).subscribe({
          next: () => this.refreshData(),
          error: (error: unknown) => this.messageService.add({
            severity: 'error',
            summary: error instanceof HttpErrorResponse && error.error?.error === 'GroupBoxNotSettled' ? 'У скриньці гуртка ще є гроші чи борги' : 'Не вдалося розформувати гурток'
          })
        });
        break;
    }
  }

  onOpenClick(groupKey: string): void {
    this.router.navigate(['/group', groupKey]);
  }

  onMemberCreate(): void {
    this.router.navigate(['/kurin', this.kurinKey(), 'member', 'upsert']);
  }

  downloadReportPdf(): void {
    if (!this.kurinKey() || this.reportDownloading()) return;

    this.reportDownloading.set(true);
    this.kurinService.downloadReportPdf(this.kurinKey()).subscribe({
      next: (response) => {
        if (response.body) {
          this.saveBlob(response.body, this.resolveReportFileName(response));
        }
      },
      error: (error) => {
        console.error('Error downloading kurin report:', error);
        this.reportDownloading.set(false);
      },
      complete: () => {
        this.reportDownloading.set(false);
      }
    });
  }

  startProfileEdit(): void {
    const kurin = this.kurinData();
    if (!kurin || !this.canEditKurinProfile()) return;
    this.profileEditMode.set(true);
    this.patchProfileForm(kurin);
  }

  cancelProfileEdit(): void {
    this.profileEditMode.set(false);
    const kurin = this.kurinData();
    if (kurin) {
      this.patchProfileForm(kurin);
    }
  }

  toggleDescription(): void {
    this.descriptionExpanded.set(!this.descriptionExpanded());
  }

  saveProfile(): void {
    const kurin = this.kurinData();
    if (!kurin || this.profileForm.invalid) return;

    const raw = this.profileForm.value;
    const request: KurinDto = {
      ...kurin,
      stanytsia: this.normalizeText(raw.stanytsia),
      regionOrCountry: this.normalizeText(raw.regionOrCountry),
      namedAfter: this.normalizeText(raw.namedAfter),
      description: this.normalizeText(raw.description)
    };

    this.profileSaving.set(true);
    this.kurinService.updateKurin(request).subscribe({
      next: (updated) => {
        this.kurinData.set(updated);
        this.kurinNumber.set(updated.number);
        this.descriptionExpanded.set(false);
        this.patchProfileForm(updated);
        this.profileEditMode.set(false);
        this.profileSaving.set(false);
      },
      error: (error) => {
        console.error('Error updating kurin profile:', error);
        this.profileSaving.set(false);
      }
    });
  }

  private patchProfileForm(kurin: KurinDto): void {
    this.profileForm.patchValue({
      stanytsia: kurin.stanytsia ?? '',
      regionOrCountry: kurin.regionOrCountry ?? '',
      namedAfter: kurin.namedAfter ?? '',
      description: kurin.description ?? ''
    }, { emitEvent: false });
    this.profileForm.markAsPristine();
  }

  private normalizeText(value: string | null | undefined): string | null {
    const text = String(value ?? '').trim();
    return text.length > 0 ? text : null;
  }

  private resolveReportFileName(response: HttpResponse<Blob>): string {
    const disposition = response.headers.get('content-disposition');
    const match = disposition?.match(/filename\*?=(?:UTF-8''|")?([^";]+)/i);
    if (match?.[1]) {
      return decodeURIComponent(match[1].replace(/"$/g, ''));
    }

    return `kurin-${this.kurinNumber() ?? this.kurinKey()}-report.pdf`;
  }

  private saveBlob(blob: Blob, fileName: string): void {
    const url = window.URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = fileName;
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    window.URL.revokeObjectURL(url);
  }
}
