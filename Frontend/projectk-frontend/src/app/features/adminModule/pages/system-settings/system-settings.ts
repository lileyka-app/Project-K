import { Component, inject, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environment';
import { ToggleSwitchModule, ToggleSwitchChangeEvent } from '@openng/optimus-ui/toggleswitch';
import { ButtonModule } from '@openng/optimus-ui/button';
import { FormsModule } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';

const ENFORCE_PRIVILEGED_MFA_KEY = 'Security__EnforcePrivilegedMFA';

@Component({
  selector: 'app-system-settings',
  imports: [ToggleSwitchModule, ButtonModule, FormsModule],
  templateUrl: './system-settings.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './system-settings.css'
})
export class SystemSettingsComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly messageService = inject(MessageService);
  private readonly apiUrl = environment.apiUrl;

  readonly enforcePrivilegedMfa = signal(false);
  readonly loading = signal(false);

  ngOnInit() {
    this.loadSettings();
  }

  loadSettings() {
    this.loading.set(true);
    this.http.get<Record<string, string>>(`${this.apiUrl}/settings`, { withCredentials: true }).subscribe({
      next: (settings) => {
        this.enforcePrivilegedMfa.set(settings?.[ENFORCE_PRIVILEGED_MFA_KEY] === 'true');
        this.loading.set(false);
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Помилка', detail: 'Не вдалося завантажити налаштування' });
        this.loading.set(false);
      }
    });
  }

  onMfaToggle(event: ToggleSwitchChangeEvent) {
    this.loading.set(true);
    const value = event.checked ? 'true' : 'false';
    this.http.put(`${this.apiUrl}/settings/${ENFORCE_PRIVILEGED_MFA_KEY}`, { value }, { withCredentials: true }).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Збережено', detail: 'Налаштування оновлено' });
        this.loading.set(false);
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Помилка', detail: 'Не вдалося оновити налаштування' });
        this.enforcePrivilegedMfa.set(!event.checked);
        this.loading.set(false);
      }
    });
  }
}
