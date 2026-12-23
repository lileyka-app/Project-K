import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { BehaviorSubject, Observable, of, tap } from 'rxjs';
import { environment } from '../../../../../environments/environment';
import { AppNotification } from '../../models/app-notification.model';
import { requestFeedback } from '../../../../shared/functions/request-feedback.function';
import { AuthService } from '../../../authModule/services/auth-service/auth.service';

/** Every page has its own toolbar and bell; the count the last one read is still good this long. */
const UNREAD_FRESH_MS = 60_000;

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly apiUrl = `${environment.apiUrl}/notifications`;
  private readonly unreadCountSubject = new BehaviorSubject<number>(0);
  private unreadReadAt: { userKey: string | undefined; at: number } | null = null;

  readonly unreadCount$ = this.unreadCountSubject.asObservable();

  getInbox(unreadOnly = false, take = 10): Observable<AppNotification[]> {
    const params = new HttpParams()
      .set('unreadOnly', unreadOnly)
      .set('take', take);

    return this.http.get<AppNotification[]>(this.apiUrl, { params });
  }

  getUnreadCount(): Observable<number> {
    return this.http.get<number>(`${this.apiUrl}/unread-count`);
  }

  refreshUnreadCount(): Observable<number> {
    const userKey = this.auth.getAuthStateValue()?.userKey;
    const read = this.unreadReadAt;
    if (read && read.userKey === userKey && Date.now() - read.at < UNREAD_FRESH_MS) {
      return of(this.unreadCountSubject.value);
    }

    return this.getUnreadCount().pipe(
      tap(count => {
        this.unreadReadAt = { userKey, at: Date.now() };
        this.unreadCountSubject.next(count);
      })
    );
  }

  markAsRead(notificationKey: string): Observable<AppNotification> {
    return this.http.put<AppNotification>(`${this.apiUrl}/${notificationKey}/read`, {}, { context: requestFeedback('silent') });
  }

  markAllAsRead(): Observable<number> {
    return this.http.put<number>(`${this.apiUrl}/read-all`, {}, { context: requestFeedback('errors') }).pipe(
      tap(() => this.unreadCountSubject.next(0))
    );
  }

  setUnreadCount(count: number): void {
    this.unreadCountSubject.next(Math.max(0, count));
  }
}
