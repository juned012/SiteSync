// src/app/core/services/api/notification.service.ts
import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, Subject, map, tap } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../models/common.models';
import { NotificationResponseDto, AnnouncementResponseDto, CreateAnnouncementDto } from '../../models/notification.models';

const BASE = environment.apiUrl;

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private http = inject(HttpClient);

  // Global reactive unread count signal across all components and dashboard
  private _unreadCount = signal<number>(0);
  readonly unreadCount = this._unreadCount.asReadonly();

  // Observable event stream for notification mutations
  private _changed$ = new Subject<void>();
  readonly changed$ = this._changed$.asObservable();

  private lastUnreadRefresh = 0;
  private unreadRefreshInFlight = false;

  refreshUnreadCount(force = false): void {
    const now = Date.now();
    if (!force && (this.unreadRefreshInFlight || now - this.lastUnreadRefresh < 10000)) {
      return;
    }
    this.unreadRefreshInFlight = true;
    this.lastUnreadRefresh = now;
    this.getUnreadCount().subscribe({
      next: (count) => {
        this._unreadCount.set(count || 0);
        this.unreadRefreshInFlight = false;
      },
      error: () => {
        this.unreadRefreshInFlight = false;
      },
    });
  }

  setUnreadCount(count: number): void {
    this._unreadCount.set(Math.max(0, count));
  }

  decrementUnreadCount(amount: number = 1): void {
    this._unreadCount.update((c) => Math.max(0, c - amount));
  }

  getMyNotifications(limit: number = 50): Observable<NotificationResponseDto[]> {
    const params = new HttpParams().set('limit', limit.toString());
    return this.http.get<ApiResponse<NotificationResponseDto[]>>(`${BASE}/notifications`, { params }).pipe(
      map((res: any) => {
        const list = res && res.data !== undefined ? res.data : res;
        return Array.isArray(list)
          ? list.map((n) =>
              typeof n?.title === 'string' && n.title.startsWith('Welcome to SiteSync!') && n.title.includes('🏗️')
                ? { ...n, title: n.title.replace(/\s*🏗️/gu, '').trim() }
                : n
            )
          : list;
      })
    );
  }

  getUnreadCount(): Observable<number> {
    return this.http.get<ApiResponse<number>>(`${BASE}/notifications/unread-count`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap((count) => {
        if (typeof count === 'number') {
          this._unreadCount.set(count);
        }
      })
    );
  }

  markAsRead(id: number): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/notifications/${id}/read`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this.decrementUnreadCount(1);
        this._changed$.next();
      })
    );
  }

  markAllAsRead(): Observable<string> {
    return this.http.patch<ApiResponse<string>>(`${BASE}/notifications/read-all`, {}).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this._unreadCount.set(0);
        this._changed$.next();
      })
    );
  }

  deleteNotification(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this.refreshUnreadCount();
        this._changed$.next();
      })
    );
  }

  clearAllNotifications(): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/clear-all`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this._unreadCount.set(0);
        this._changed$.next();
      })
    );
  }

  getAnnouncements(): Observable<AnnouncementResponseDto[]> {
    return this.http.get<ApiResponse<AnnouncementResponseDto[]>>(`${BASE}/notifications/announcements`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res))
    );
  }

  sendAnnouncement(dto: CreateAnnouncementDto): Observable<number> {
    return this.http.post<ApiResponse<number>>(`${BASE}/notifications/announcements`, dto).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this.refreshUnreadCount();
        this._changed$.next();
      })
    );
  }

  createAnnouncement(dto: CreateAnnouncementDto): Observable<number> {
    return this.sendAnnouncement(dto);
  }

  deleteAnnouncement(id: number): Observable<string> {
    return this.http.delete<ApiResponse<string>>(`${BASE}/notifications/announcements/${id}`).pipe(
      map((res: any) => (res && res.data !== undefined ? res.data : res)),
      tap(() => {
        this._changed$.next();
      })
    );
  }
}
