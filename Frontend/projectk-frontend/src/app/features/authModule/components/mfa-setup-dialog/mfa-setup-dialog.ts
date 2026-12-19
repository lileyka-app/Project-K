
import { Component, inject, ChangeDetectionStrategy, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { ButtonModule } from '@openng/optimus-ui/button';
import { DialogModule } from '@openng/optimus-ui/dialog';
import { InputOtpModule } from '@openng/optimus-ui/inputotp';
import { AuthService, MfaSetupResponse } from '../../services/auth-service/auth.service';

@Component({
  selector: 'app-mfa-setup-dialog',
  imports: [FormsModule, DialogModule, ButtonModule, InputOtpModule],
  templateUrl: './mfa-setup-dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './mfa-setup-dialog.css'
})
export class MfaSetupDialogComponent {
  private readonly authService = inject(AuthService);
  private readonly messageService = inject(MessageService);

  readonly enabled = output<void>();

  readonly visible = signal(false);
  readonly mandatory = signal(false);
  readonly loadingSetup = signal(false);
  readonly saving = signal(false);
  readonly setup = signal<MfaSetupResponse | null>(null);
  readonly verificationCode = signal('');
  readonly recoveryCodes = signal<string[]>([]);

  get canEnable(): boolean {
    return this.verificationCode().length === 6 && !this.saving() && !this.loadingSetup();
  }

  show(mandatory = false): void {
    this.mandatory.set(mandatory);
    this.visible.set(true);
    this.loadingSetup.set(true);
    this.saving.set(false);
    this.setup.set(null);
    this.verificationCode.set('');
    this.recoveryCodes.set([]);

    this.authService.getMfaSetup().subscribe({
      next: setup => {
        this.setup.set(setup);
        this.loadingSetup.set(false);
      },
      error: () => {
        this.loadingSetup.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'MFA',
          detail: 'Не вдалося завантажити дані для налаштування.'
        });
      }
    });
  }

  onCodeChange(value: string | number | null): void {
    this.verificationCode.set(String(value ?? '').replace(/\D/g, '').slice(0, 6));
  }

  enable(): void {
    if (!this.canEnable) {
      return;
    }

    this.saving.set(true);
    this.authService.enableMfa(this.verificationCode()).subscribe({
      next: response => {
        this.saving.set(false);
        this.recoveryCodes.set(response.recoveryCodes ?? []);
        this.enabled.emit();
        this.messageService.add({
          severity: 'success',
          summary: 'MFA',
          detail: 'Двофакторну автентифікацію увімкнено.'
        });
      },
      error: () => {
        this.saving.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'MFA',
          detail: 'Код не підійшов. Перевір застосунок і спробуй ще раз.'
        });
      }
    });
  }

  closeAfterSavingCodes(): void {
    this.visible.set(false);
    this.recoveryCodes.set([]);
  }
}
