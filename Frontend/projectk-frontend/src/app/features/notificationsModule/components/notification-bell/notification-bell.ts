import { Component, DestroyRef, ElementRef, HostListener, inject, OnInit, ChangeDetectionStrategy, signal } from '@angular/core';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ButtonModule } from '@openng/optimus-ui/button';
import { NotificationService } from '../../services/notification-service/notification.service';
import { AppNotification, AppNotificationSeverity } from '../../models/app-notification.model';
import { LocalUtcDatePipe } from '../../../../shared/pipes/local-utc-date.pipe';

@Component({
  selector: 'app-notification-bell',
  imports: [ButtonModule, LocalUtcDatePipe],
  templateUrl: './notification-bell.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './notification-bell.css'
})
export class NotificationBellComponent implements OnInit {
  private readonly notificationService = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly elementRef = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly router = inject(Router);

  readonly notifications = signal<AppNotification[]>([]);
  readonly unreadCount = signal(0);
  readonly isOpen = signal(false);
  readonly isLoading = signal(false);

  ngOnInit(): void {
    this.notificationService.unreadCount$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(count => {
        this.unreadCount.set(count);
      });

    this.refreshUnreadCount();
  }

  toggle(): void {
    this.isOpen.set(!this.isOpen());
    if (this.isOpen()) {
      this.loadInbox();
    }
  }

  @HostListener('document:click', ['$event'])
  closeOnOutsideClick(event: MouseEvent): void {
    if (this.isOpen() && !this.elementRef.nativeElement.contains(event.target as Node | null)) {
      this.isOpen.set(false);
    }
  }

  loadInbox(): void {
    this.isLoading.set(true);
    this.notificationService.getInbox(false, 10)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: notifications => {
          this.notifications.set(notifications);
          this.isLoading.set(false);
        },
        error: () => {
          this.notifications.set([]);
          this.isLoading.set(false);
        }
      });
  }

  markAllAsRead(): void {
    if (!this.notifications().some(notification => !notification.isRead)) {
      return;
    }

    this.notificationService.markAllAsRead()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        const readAtUtc = new Date().toISOString();
        this.notifications.set(this.notifications().map(notification => ({
          ...notification,
          isRead: true,
          readAtUtc: notification.readAtUtc ?? readAtUtc
        })));
      });
  }

  openNotification(notification: AppNotification): void {
    const route = notification.route;
    const navigate = (): void => {
      this.isOpen.set(false);
      if (route) {
        this.router.navigateByUrl(route);
      }
    };

    if (notification.isRead) {
      navigate();
      return;
    }

    this.notificationService.markAsRead(notification.notificationKey)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updated => {
          this.notifications.set(this.notifications().map(item =>
            item.notificationKey === updated.notificationKey ? updated : item
          ));
          this.notificationService.setUnreadCount(this.unreadCount() - 1);
          navigate();
        },
        error: () => navigate()
      });
  }

  severityClass(severity: AppNotificationSeverity): string {
    return `notification-row--${severity.toLowerCase()}`;
  }

  private refreshUnreadCount(): void {
    this.notificationService.refreshUnreadCount()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ error: () => this.notificationService.setUnreadCount(0) });
  }
}
